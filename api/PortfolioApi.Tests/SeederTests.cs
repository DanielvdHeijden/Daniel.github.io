using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Auth;
using PortfolioApi.Data;
using PortfolioApi.Dtos;
using PortfolioApi.Tests.Infrastructure;

namespace PortfolioApi.Tests;

// Tests voor DbSeeder: de rollen en de lokale Editor/Admin-gebruikers.
public class SeederTests
{
    [Fact]
    public async Task Opstarten_MaaktDeDrieRollenAan()
    {
        // Arrange
        using var factory = new PortfolioApiFactory();

        // Act: de API starten (de seeder draait in Program.cs)
        factory.MaakClient();

        // Assert
        var rollen = await factory.MetDatabaseAsync(db => db.Roles.Select(r => r.Name!).ToListAsync());
        Assert.Equal(Roles.Alle.Order(), rollen.Order());
    }

    [Fact]
    public async Task SeederTweeKeerDraaien_MaaktGeenDubbeleRollenOfGebruikers()
    {
        // Arrange
        var email = PortfolioApiFactory.NieuwEmail();
        using var factory = new PortfolioApiFactory();
        using var metAdmin = factory.WithWebHostBuilder(b => b
            .UseSetting("Seed:Admin:Email", email)
            .UseSetting("Seed:Admin:Password", PortfolioApiFactory.NieuwWachtwoord()));
        metAdmin.CreateClient();

        // Act: nog een keer seeden
        await DbSeeder.SeedAsync(metAdmin.Services);

        // Assert
        Assert.Equal(3, await factory.MetDatabaseAsync(db => db.Roles.CountAsync()));
        Assert.Equal(1, await factory.MetDatabaseAsync(db => db.Users.CountAsync(u => u.Email == email)));
    }

    [Theory]
    [InlineData("Seed:Editor", Roles.Editor)]
    [InlineData("Seed:Admin", Roles.Admin)]
    public async Task SeedGebruikerUitConfiguratie_KrijgtRolEnMagSchrijven(string sectie, string rol)
    {
        // Arrange: e-mail en wachtwoord via configuratie, zoals user-secrets dat lokaal doen
        var email = PortfolioApiFactory.NieuwEmail();
        var wachtwoord = PortfolioApiFactory.NieuwWachtwoord();
        using var factory = new PortfolioApiFactory();
        using var metSeed = factory.WithWebHostBuilder(b => b
            .UseSetting($"{sectie}:Email", email)
            .UseSetting($"{sectie}:Password", wachtwoord));
        var client = metSeed.CreateDefaultClient(new Uri("https://localhost"), new CsrfTokenHandler(), new CookieContainerHandler());

        // Act
        var login = await PortfolioApiFactory.LoginAsync(client, email, wachtwoord);
        var schrijven = await client.PostAsJsonAsync("/api/blogposts",
            new BlogpostCreateDto { Titel = $"Geseed als {rol}", Inhoud = "x", Publicatiedatum = new DateTime(2026, 1, 1) });

        // Assert
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.Created, schrijven.StatusCode);

        using var scope = metSeed.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        Assert.Equal([rol], await userManager.GetRolesAsync((await userManager.FindByEmailAsync(email))!));
    }

    [Fact]
    public async Task ZonderSeedInstellingen_WordtGeenGebruikerAangemaakt()
    {
        // Arrange
        using var factory = new PortfolioApiFactory();

        // Act
        factory.MaakClient();

        // Assert: alleen rollen, geen accounts (er staan geen wachtwoorden in de repository)
        Assert.Equal(0, await factory.MetDatabaseAsync(db => db.Users.CountAsync()));
    }
}
