using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor de vijf routes onder /api/projects, via echte HTTP-requests.
public class ProjectsTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public ProjectsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static ProjectCreateDto GeldigProject(string titel = "Nieuw project") => new()
    {
        Titel = titel,
        Beschrijving = "Een REST-API met ASP.NET Core",
        Categorie = "School",
        GitHubUrl = "https://github.com/voorbeeld/api",
        Datum = new DateTime(2026, 3, 10)
    };

    private static ProjectUpdateDto GewijzigdProject() => new()
    {
        Titel = "Gewijzigde titel",
        Beschrijving = "Gewijzigde beschrijving",
        Categorie = "Hobby",
        GitHubUrl = null,
        Datum = new DateTime(2026, 4, 20)
    };

    // ---------- GET /api/projects ----------

    [Fact]
    public async Task GetAll_ZonderAanmelding_Geeft200MetProjecten()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync("Project voor GetAll");
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/projects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var projecten = await response.Content.ReadFromJsonAsync<List<ProjectDto>>();
        var gevonden = Assert.Single(projecten!, p => p.Id == bestaand.Id);
        Assert.Equal("Project voor GetAll", gevonden.Titel);
        Assert.Equal("School", gevonden.Categorie);
    }

    // ---------- GET /api/projects/{id} ----------

    [Fact]
    public async Task GetById_BestaandId_Geeft200MetJuisteGegevens()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync("Project voor GetById");
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync($"/api/projects/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.Equal(bestaand.Id, project!.Id);
        Assert.Equal(bestaand.Titel, project.Titel);
        Assert.Equal(bestaand.Beschrijving, project.Beschrijving);
        Assert.Equal(bestaand.GitHubUrl, project.GitHubUrl);
        Assert.Equal(bestaand.Datum, project.Datum);
    }

    [Fact]
    public async Task GetById_OnbekendId_Geeft404()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/projects/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- POST /api/projects ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Create_AlsEditorOfAdmin_Geeft201EnSlaatProjectOp(string rol)
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(rol);
        var nieuw = GeldigProject($"Aangemaakt door {rol}");

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", nieuw);

        // Assert: response
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var aangemaakt = await response.Content.ReadFromJsonAsync<ProjectDto>();
        Assert.True(aangemaakt!.Id > 0);
        Assert.Equal(nieuw.Titel, aangemaakt.Titel);
        Assert.Equal(nieuw.Categorie, aangemaakt.Categorie);
        Assert.EndsWith($"/api/projects/{aangemaakt.Id}", response.Headers.Location!.ToString());

        // Assert: het project staat echt in de database
        var inDb = await _factory.MetDatabaseAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == aangemaakt.Id));
        Assert.Equal(nieuw.Titel, inDb.Titel);
        Assert.Equal(nieuw.Beschrijving, inDb.Beschrijving);
        Assert.Equal(nieuw.GitHubUrl, inDb.GitHubUrl);
        Assert.Equal(nieuw.Datum, inDb.Datum);
    }

    [Fact]
    public async Task Create_ZonderAanmelding_Geeft401EnSlaatNietsOp()
    {
        // Arrange
        var client = _factory.MaakClient();
        var nieuw = GeldigProject("Anoniem project");

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", nieuw);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Titel == "Anoniem project")));
    }

    [Fact]
    public async Task Create_AlsGast_Geeft403EnSlaatNietsOp()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);
        var nieuw = GeldigProject("Project van gast");

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", nieuw);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Titel == "Project van gast")));
    }

    [Fact]
    public async Task Create_OngeldigeInvoer_Geeft400EnSlaatNietsOp()
    {
        // Arrange: titel en categorie ontbreken
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var ongeldig = new { beschrijving = "Ongeldig project zonder titel" };

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", ongeldig);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Titel", body);
        Assert.Contains("Categorie", body);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Beschrijving == "Ongeldig project zonder titel")));
    }

    // ---------- PUT /api/projects/{id} ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Update_AlsEditorOfAdmin_Geeft204EnWijzigtGegevens(string rol)
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(rol);
        var wijziging = GewijzigdProject();

        // Act
        var response = await client.PutAsJsonAsync($"/api/projects/{bestaand.Id}", wijziging);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == bestaand.Id));
        Assert.Equal(wijziging.Titel, inDb.Titel);
        Assert.Equal(wijziging.Beschrijving, inDb.Beschrijving);
        Assert.Equal(wijziging.Categorie, inDb.Categorie);
        Assert.Null(inDb.GitHubUrl);
        Assert.Equal(wijziging.Datum, inDb.Datum);
    }

    [Fact]
    public async Task Update_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);

        // Act
        var response = await client.PutAsJsonAsync("/api/projects/999999", GewijzigdProject());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_OngeldigeInvoer_Geeft400EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var ongeldig = new { titel = "", beschrijving = "x", categorie = "x" };

        // Act
        var response = await client.PutAsJsonAsync($"/api/projects/{bestaand.Id}", ongeldig);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    [Fact]
    public async Task Update_ZonderAanmelding_Geeft401EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = _factory.MaakClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/projects/{bestaand.Id}", GewijzigdProject());

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    [Fact]
    public async Task Update_AlsGast_Geeft403EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.PutAsJsonAsync($"/api/projects/{bestaand.Id}", GewijzigdProject());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Projects.AsNoTracking().SingleAsync(p => p.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    // ---------- DELETE /api/projects/{id} ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Delete_AlsEditorOfAdmin_Geeft204EnVerwijdertProject(string rol)
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(rol);

        // Act
        var response = await client.DeleteAsync($"/api/projects/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Id == bestaand.Id)));
        var daarna = await client.GetAsync($"/api/projects/{bestaand.Id}");
        Assert.Equal(HttpStatusCode.NotFound, daarna.StatusCode);
    }

    [Fact]
    public async Task Delete_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Admin);

        // Act
        var response = await client.DeleteAsync("/api/projects/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ZonderAanmelding_Geeft401EnProjectBlijftBestaan()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = _factory.MaakClient();

        // Act
        var response = await client.DeleteAsync($"/api/projects/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Id == bestaand.Id)));
    }

    [Fact]
    public async Task Delete_AlsGast_Geeft403EnProjectBlijftBestaan()
    {
        // Arrange
        var bestaand = await _factory.VoegProjectToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.DeleteAsync($"/api/projects/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await _factory.MetDatabaseAsync(db => db.Projects.AnyAsync(p => p.Id == bestaand.Id)));
    }
}
