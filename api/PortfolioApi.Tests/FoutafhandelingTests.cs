using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor de foutafhandeling: elke fout komt als ProblemDetails terug,
// met een duidelijke melding en zonder interne details.
public class FoutafhandelingTests : IClassFixture<PortfolioApiFactory>
{
    private const string ProblemJson = "application/problem+json";

    private readonly PortfolioApiFactory _factory;

    public FoutafhandelingTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    // ---------- 404: niet gevonden ----------

    [Theory]
    [InlineData("/api/projects/999999", "Project niet gevonden", "Er bestaat geen project met id 999999.")]
    [InlineData("/api/blogposts/999999", "Blogpost niet gevonden", "Er bestaat geen blogpost met id 999999.")]
    public async Task OnbekendId_Geeft404MetDuidelijkeMelding(string url, string titel, string detail)
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync(url);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(404, problem!.Status);
        Assert.Equal(titel, problem.Title);
        Assert.Equal(detail, problem.Detail);
    }

    [Fact]
    public async Task IdIsGeenGetal_Geeft404()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/projects/abc");

        // Assert: de route {id:int} matcht niet, dus 404 in plaats van een crash
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- 401 / 403: ook met een ProblemDetails-body ----------

    [Fact]
    public async Task ZonderAanmelding_Geeft401MetProblemDetails()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.DeleteAsync("/api/blogposts/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(401, problem!.Status);
    }

    [Fact]
    public async Task AlsGast_Geeft403MetProblemDetails()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.DeleteAsync("/api/blogposts/1");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(403, problem!.Status);
    }

    // ---------- 400: ongeldige invoer, met per veld de fout ----------

    [Theory]
    [InlineData("""{ "titel": "Zonder datum", "beschrijving": "x", "categorie": "x" }""", "Datum", "Datum is verplicht.")]
    [InlineData("""{ "titel": "Foute url", "beschrijving": "x", "categorie": "x", "datum": "2026-01-01", "gitHubUrl": "geen-url" }""", "GitHubUrl", "GitHubUrl moet een geldige URL zijn")]
    [InlineData("""{ "titel": "   ", "beschrijving": "x", "categorie": "x", "datum": "2026-01-01" }""", "Titel", "Titel is verplicht.")]
    public async Task Project_OngeldigVeld_Geeft400MetFoutPerVeld(string json, string veld, string melding)
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var body = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/projects", body);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.True(problem!.Errors.ContainsKey(veld), $"Verwachtte een fout voor '{veld}'.");
        Assert.Contains(problem.Errors[veld], fout => fout.StartsWith(melding));
    }

    [Fact]
    public async Task Project_TeLangeTitel_Geeft400()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var project = new { titel = new string('a', 201), beschrijving = "x", categorie = "x", datum = "2026-01-01" };

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", project);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Titel mag maximaal 200 tekens zijn.", problem!.Errors["Titel"]);
    }

    [Fact]
    public async Task Blogpost_ZonderPublicatiedatum_Geeft400EnSlaatNietsOp()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var blogpost = new { titel = "Blogpost zonder datum", inhoud = "x" };

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", blogpost);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Publicatiedatum is verplicht.", problem!.Errors["Publicatiedatum"]);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Titel == "Blogpost zonder datum")));
    }

    [Fact]
    public async Task OngeldigeJson_Geeft400()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var kapot = new StringContent("{ \"titel\": ", Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/api/blogposts", kapot);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/auth/login?useCookies=true")]
    [InlineData("/api/auth/register")]
    public async Task IdentityRoute_OngeldigeJsonInDevelopment_Geeft400GeenServerfout(string url)
    {
        // Arrange: in Development gooien de Identity-routes bij kapotte JSON een exception.
        // Die moet als 400 terugkomen, niet als 500. (Komma na het laatste veld, zoals in Swagger.)
        using var factory = new PortfolioApiFactory();
        using var development = factory.WithWebHostBuilder(b => b.UseEnvironment("Development"));
        var client = development.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var kapot = new StringContent("{ \"email\": \"a@example.com\", \"password\": \"Test123!\", }", Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync(url, kapot);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Ongeldig verzoek", problem!.Title);
    }

    // ---------- 500: onverwachte fout ----------

    [Fact]
    public async Task OnverwachteFout_Geeft500ZonderInterneDetails()
    {
        // Arrange: een eigen API-instantie waarin we de database "kapot" maken,
        // zodat de andere tests hier geen last van hebben.
        using var factory = new PortfolioApiFactory();
        var client = factory.MaakClient();
        await factory.MetDatabaseAsync(db => db.Database.ExecuteSqlRawAsync("DROP TABLE Projects"));

        // Act
        var response = await client.GetAsync("/api/projects");

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Er ging iets mis op de server", body);
        Assert.Contains("traceId", body);              // om de fout in de logs terug te vinden
        Assert.DoesNotContain("Projects", body);       // geen tabelnamen
        Assert.DoesNotContain("SQLite", body);         // geen databasedetails
        Assert.DoesNotContain("   at ", body);         // geen stacktrace
    }
}
