using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor registratie, login, logout en /me met de echte Identity-configuratie.
public class AuthTests : IClassFixture<PortfolioApiFactory>
{
    private readonly PortfolioApiFactory _factory;

    public AuthTests(PortfolioApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<IList<string>> RollenInDatabaseAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return user == null ? [] : await userManager.GetRolesAsync(user);
    }

    // ---------- POST /api/auth/register ----------

    [Fact]
    public async Task Register_GeldigeGegevens_Geeft201EnRolGast()
    {
        // Arrange
        var client = _factory.MaakClient();
        var dto = new RegisterDto { Email = PortfolioApiFactory.NieuwEmail(), Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.Equal(dto.Email, gebruiker!.Email);
        Assert.Equal([Roles.Gast], gebruiker.Rollen);
        Assert.Equal([Roles.Gast], await RollenInDatabaseAsync(dto.Email));
    }

    [Theory]
    [InlineData(Roles.Admin)]
    [InlineData(Roles.Editor)]
    public async Task Register_MetRolInBody_KrijgtTochAlleenGast(string gevraagdeRol)
    {
        // Arrange: een kwaadwillende client probeert zelf een rol mee te sturen
        var client = _factory.MaakClient();
        var email = PortfolioApiFactory.NieuwEmail();
        var body = new { email, wachtwoord = PortfolioApiFactory.NieuwWachtwoord(), rol = gevraagdeRol, rollen = new[] { gevraagdeRol } };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", body);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal([Roles.Gast], await RollenInDatabaseAsync(email));
    }

    [Fact]
    public async Task Register_BestaandEmail_Geeft400()
    {
        // Arrange
        var (email, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.MaakClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto { Email = email, Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("DuplicateEmail", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Register_ZwakWachtwoord_Geeft400EnMaaktGeenGebruiker()
    {
        // Arrange
        var client = _factory.MaakClient();
        var email = PortfolioApiFactory.NieuwEmail();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterDto { Email = email, Wachtwoord = "kort" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("PasswordTooShort", await response.Content.ReadAsStringAsync());
        Assert.Empty(await RollenInDatabaseAsync(email));
    }

    [Fact]
    public async Task Register_OngeldigEmail_Geeft400()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterDto { Email = "geen-emailadres", Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Email", await response.Content.ReadAsStringAsync());
    }

    // ---------- POST /api/auth/login ----------

    [Fact]
    public async Task Login_GeldigeGegevens_Geeft200EnHttpOnlyAuthCookie()
    {
        // Arrange: client zonder cookie-opslag, zodat we de Set-Cookie header zelf kunnen bekijken
        var (email, wachtwoord) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Wachtwoord = wachtwoord });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gebruiker = await response.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.Equal(email, gebruiker!.Email);
        Assert.Equal([Roles.Gast], gebruiker.Rollen);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("portfolio.auth="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_FoutWachtwoord_Geeft401ZonderCookie()
    {
        // Arrange
        var (email, _) = await _factory.MaakGebruikerAsync(Roles.Gast);
        var client = _factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = email, Wachtwoord = "Fout-Wachtwoord-1!" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies)
                     && cookies.Any(c => c.StartsWith("portfolio.auth=")));
    }

    [Fact]
    public async Task Login_OnbekendeGebruiker_Geeft401()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/login",
            new LoginDto { Email = PortfolioApiFactory.NieuwEmail(), Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RegisterEnLogin_ViaHttp_GeeftToegangTotMe()
    {
        // Arrange: de volledige flow zoals een SPA hem doet
        var client = _factory.MaakClient();
        var dto = new RegisterDto { Email = PortfolioApiFactory.NieuwEmail(), Wachtwoord = PortfolioApiFactory.NieuwWachtwoord() };
        await client.PostAsJsonAsync("/api/auth/register", dto);

        // Act
        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { Email = dto.Email, Wachtwoord = dto.Wachtwoord });
        var me = await client.GetAsync("/api/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var gebruiker = await me.Content.ReadFromJsonAsync<GebruikerDto>();
        Assert.Equal(dto.Email, gebruiker!.Email);
        Assert.Equal([Roles.Gast], gebruiker.Rollen);
    }

    // ---------- GET /api/auth/me en POST /api/auth/logout ----------

    [Fact]
    public async Task Me_ZonderAanmelding_Geeft401()
    {
        // Arrange
        var client = _factory.MaakClient();

        // Act
        var response = await client.GetAsync("/api/auth/me");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_NaLogin_Geeft204EnDaarnaGeenToegangMeer()
    {
        // Arrange
        var client = await _factory.MaakIngelogdeClientAsync(Roles.Editor);

        // Act
        var logout = await client.PostAsync("/api/auth/logout", null);
        var schrijven = await client.PostAsJsonAsync("/api/projects",
            new ProjectCreateDto { Titel = "Na logout", Beschrijving = "x", Categorie = "x", Datum = new DateTime(2026, 1, 1) });

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, schrijven.StatusCode);
    }
}
