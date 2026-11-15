using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor de vijf routes onder /api/blogposts, via echte HTTP-requests.
public class BlogpostsTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public BlogpostsTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private static BlogpostCreateDto GeldigeBlogpost(string titel = "Nieuwe blogpost") => new()
    {
        Titel = titel,
        Inhoud = "Vandaag heb ik Identity toegevoegd aan mijn API.",
        Publicatiedatum = new DateTime(2026, 5, 1)
    };

    private static BlogpostUpdateDto GewijzigdeBlogpost() => new()
    {
        Titel = "Gewijzigde blogpost",
        Inhoud = "Gewijzigde inhoud",
        Publicatiedatum = new DateTime(2026, 6, 30)
    };

    // ---------- GET /api/blogposts ----------

    [Fact]
    public async Task GetAll_ZonderAanmelding_Geeft200MetBlogposts()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync("Blogpost voor GetAll");
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/blogposts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogposts = await response.Content.ReadFromJsonAsync<List<BlogpostDto>>();
        var gevonden = Assert.Single(blogposts!, b => b.Id == bestaand.Id);
        Assert.Equal("Blogpost voor GetAll", gevonden.Titel);
        Assert.Equal(bestaand.Inhoud, gevonden.Inhoud);
    }

    // ---------- GET /api/blogposts/{id} ----------

    [Fact]
    public async Task GetById_BestaandId_Geeft200MetJuisteGegevens()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync("Blogpost voor GetById");
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync($"/api/blogposts/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostDto>();
        Assert.Equal(bestaand.Id, blogpost!.Id);
        Assert.Equal(bestaand.Titel, blogpost.Titel);
        Assert.Equal(bestaand.Inhoud, blogpost.Inhoud);
        Assert.Equal(bestaand.Publicatiedatum, blogpost.Publicatiedatum);
    }

    [Fact]
    public async Task GetById_OnbekendId_Geeft404()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/blogposts/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- POST /api/blogposts ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Create_AlsEditorOfAdmin_Geeft201EnSlaatBlogpostOp(string rol)
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(rol);
        var nieuw = GeldigeBlogpost($"Geschreven door {rol}");

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", nieuw);

        // Assert: response
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var aangemaakt = await response.Content.ReadFromJsonAsync<BlogpostDto>();
        Assert.True(aangemaakt!.Id > 0);
        Assert.Equal(nieuw.Titel, aangemaakt.Titel);
        Assert.EndsWith($"/api/blogposts/{aangemaakt.Id}", response.Headers.Location!.ToString());

        // Assert: de blogpost staat echt in de database
        var inDb = await _factory.MetDatabaseAsync(db => db.Blogposts.AsNoTracking().SingleAsync(b => b.Id == aangemaakt.Id));
        Assert.Equal(nieuw.Titel, inDb.Titel);
        Assert.Equal(nieuw.Inhoud, inDb.Inhoud);
        Assert.Equal(nieuw.Publicatiedatum, inDb.Publicatiedatum);
    }

    [Fact]
    public async Task Create_ZonderAanmelding_Geeft401EnSlaatNietsOp()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", GeldigeBlogpost("Anonieme blogpost"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Titel == "Anonieme blogpost")));
    }

    [Fact]
    public async Task Create_AlsGast_Geeft403EnSlaatNietsOp()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", GeldigeBlogpost("Blogpost van gast"));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Titel == "Blogpost van gast")));
    }

    [Fact]
    public async Task Create_OngeldigeInvoer_Geeft400EnSlaatNietsOp()
    {
        // Arrange: inhoud ontbreekt
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var ongeldig = new { titel = "Blogpost zonder inhoud" };

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", ongeldig);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Inhoud", await response.Content.ReadAsStringAsync());
        Assert.False(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Titel == "Blogpost zonder inhoud")));
    }

    // ---------- PUT /api/blogposts/{id} ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Update_AlsEditorOfAdmin_Geeft204EnWijzigtGegevens(string rol)
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(rol);
        var wijziging = GewijzigdeBlogpost();

        // Act
        var response = await client.PutAsJsonAsync($"/api/blogposts/{bestaand.Id}", wijziging);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Blogposts.AsNoTracking().SingleAsync(b => b.Id == bestaand.Id));
        Assert.Equal(wijziging.Titel, inDb.Titel);
        Assert.Equal(wijziging.Inhoud, inDb.Inhoud);
        Assert.Equal(wijziging.Publicatiedatum, inDb.Publicatiedatum);
    }

    [Fact]
    public async Task Update_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);

        // Act
        var response = await client.PutAsJsonAsync("/api/blogposts/999999", GewijzigdeBlogpost());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_OngeldigeInvoer_Geeft400EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);
        var ongeldig = new { titel = "Nieuwe titel", inhoud = "" };

        // Act
        var response = await client.PutAsJsonAsync($"/api/blogposts/{bestaand.Id}", ongeldig);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Blogposts.AsNoTracking().SingleAsync(b => b.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    [Fact]
    public async Task Update_ZonderAanmelding_Geeft401EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = _factory.MaakClient();

        // Act
        var response = await client.PutAsJsonAsync($"/api/blogposts/{bestaand.Id}", GewijzigdeBlogpost());

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Blogposts.AsNoTracking().SingleAsync(b => b.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    [Fact]
    public async Task Update_AlsGast_Geeft403EnWijzigtNiets()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.PutAsJsonAsync($"/api/blogposts/{bestaand.Id}", GewijzigdeBlogpost());

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var inDb = await _factory.MetDatabaseAsync(db => db.Blogposts.AsNoTracking().SingleAsync(b => b.Id == bestaand.Id));
        Assert.Equal(bestaand.Titel, inDb.Titel);
    }

    // ---------- DELETE /api/blogposts/{id} ----------

    [Theory]
    [InlineData(Roles.Editor)]
    [InlineData(Roles.Admin)]
    public async Task Delete_AlsEditorOfAdmin_Geeft204EnVerwijdertBlogpost(string rol)
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(rol);

        // Act
        var response = await client.DeleteAsync($"/api/blogposts/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Id == bestaand.Id)));
        var daarna = await client.GetAsync($"/api/blogposts/{bestaand.Id}");
        Assert.Equal(HttpStatusCode.NotFound, daarna.StatusCode);
    }

    [Fact]
    public async Task Delete_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Admin);

        // Act
        var response = await client.DeleteAsync("/api/blogposts/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ZonderAanmelding_Geeft401EnBlogpostBlijftBestaan()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = _factory.MaakClient();

        // Act
        var response = await client.DeleteAsync($"/api/blogposts/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Id == bestaand.Id)));
    }

    [Fact]
    public async Task Delete_AlsGast_Geeft403EnBlogpostBlijftBestaan()
    {
        // Arrange
        var bestaand = await _factory.VoegBlogpostToeAsync();
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Gast);

        // Act
        var response = await client.DeleteAsync($"/api/blogposts/{bestaand.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await _factory.MetDatabaseAsync(db => db.Blogposts.AnyAsync(b => b.Id == bestaand.Id)));
    }
}
