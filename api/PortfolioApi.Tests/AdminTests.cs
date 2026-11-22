using System.Net;
using System.Net.Http.Json;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor de beheerroute (uitbreiding) en het opnieuw inloggen na een rolwijziging.
public class AdminTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public AdminTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task MaakEditor_AlsAdmin_Geeft200EnGastWordtEditor()
    {
        // Arrange
        var (gastEmail, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var admin = await _factory.MaakIngelogdeClientAsync(Roles.Admin);

        // Act
        var response = await admin.PostAsJsonAsync("/api/admin/editors", new RolToekennenDto { Email = gastEmail });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.Equal([Roles.Editor], gebruiker!.Rollen);
    }

    [Theory]
    [InlineData(Roles.Gast)]
    [InlineData(Roles.Editor)]
    public async Task MaakEditor_ZonderAdminRol_Geeft403(string rol)
    {
        // Arrange
        var (gastEmail, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = await _factory.MaakIngelogdeClientAsync(rol);

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/editors", new RolToekennenDto { Email = gastEmail });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task MaakEditor_ZonderAanmelding_Geeft401()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/admin/editors", new RolToekennenDto { Email = "iemand@example.com" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MaakEditor_OnbekendeGebruiker_Geeft404()
    {
        // Arrange
        var admin = await _factory.MaakIngelogdeClientAsync(Roles.Admin);

        // Act
        var response = await admin.PostAsJsonAsync("/api/admin/editors", new RolToekennenDto { Email = PortfolioApiFactory.NieuwEmail() });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RolWijziging_OudeCookieWordtOngeldig_NaOpnieuwInloggenWelSchrijfrechten()
    {
        // Arrange: een ingelogde gast
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var gast = _factory.MaakClient();
        await gast.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Wachtwoord = wachtwoord });
        var admin = await _factory.MaakIngelogdeClientAsync(Roles.Admin);
        var project = new ProjectCreateDto { Titel = "Na rolwijziging", Beschrijving = "x", Categorie = "x", Datum = new DateTime(2026, 1, 1) };

        // Act
        await admin.PostAsJsonAsync("/api/admin/editors", new RolToekennenDto { Email = email });
        var metOudeCookie = await gast.PostAsJsonAsync("/api/projects", project);
        await gast.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Wachtwoord = wachtwoord });
        var naOpnieuwInloggen = await gast.PostAsJsonAsync("/api/projects", project);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, metOudeCookie.StatusCode);
        Assert.Equal(HttpStatusCode.Created, naOpnieuwInloggen.StatusCode);
    }
}
