using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor de CSRF-bescherming (Auth/CsrfBescherming.cs en GET /api/security/csrf).
public class CsrfTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public CsrfTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static ProjectCreateDto NieuwProject(string titel) => new()
    {
        Titel = titel,
        Beschrijving = "CSRF-test",
        Categorie = "School",
        Datum = new DateTime(2026, 12, 1)
    };

    private async Task<HttpClient> IngelogdZonderCsrfTokenAsync(string rol)
    {
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(rol);
        var client = _factory.MaakClientZonderCsrfToken();
        (await PortfolioApiFactory.LoginAsync(client, email, wachtwoord)).EnsureSuccessStatusCode();
        return client;
    }

    [Fact]
    public async Task CsrfRoute_GeeftTokenEnHttpOnlyCookie()
    {
        // Arrange
        var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

        // Act
        var response = await client.GetAsync("/api/security/csrf");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.False(string.IsNullOrWhiteSpace(body!["token"]));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(CsrfBescherming.CookieNaam + "="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString() ?? "");
    }

    [Fact]
    public async Task Schrijven_IngelogdZonderToken_Geeft400EnSlaatNietsOp()
    {
        // Arrange: een Editor mag schrijven, maar stuurt geen CSRF-token mee (zoals een vreemde website)
        var client = await IngelogdZonderCsrfTokenAsync(Roles.Editor);
        var titel = $"Zonder token {Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", NieuwProject(titel));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("CSRF", await response.Content.ReadAsStringAsync());
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Titel == titel)));
    }

    [Fact]
    public async Task Schrijven_IngelogdMetOngeldigToken_Geeft400EnSlaatNietsOp()
    {
        // Arrange
        var client = await IngelogdZonderCsrfTokenAsync(Roles.Editor);
        var titel = $"Nep-token {Guid.NewGuid():N}";
        client.DefaultRequestHeaders.Add(CsrfBescherming.HeaderNaam, "nep-token");

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", NieuwProject(titel));

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Titel == titel)));
    }

    [Fact]
    public async Task Schrijven_IngelogdMetGeldigToken_Geeft201()
    {
        // Arrange: MaakIngelogdeClientAsync haalt bij elk schrijvend request een token op
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var titel = $"Met token {Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", NieuwProject(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Titel == titel)));
    }

    [Fact]
    public async Task Logout_ZonderToken_Geeft400EnBlijftIngelogd()
    {
        // Arrange
        var client = await IngelogdZonderCsrfTokenAsync(Roles.Gast);

        // Act
        var logout = await client.PostAsync("/api/auth/logout", null);
        var me = await client.GetAsync("/api/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, logout.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Lezen_ZonderToken_Geeft200()
    {
        // Arrange: GET-requests hebben geen token nodig, ook niet als je ingelogd bent
        var client = await IngelogdZonderCsrfTokenAsync(Roles.Gast);

        // Act
        var response = await client.GetAsync("/api/projects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
