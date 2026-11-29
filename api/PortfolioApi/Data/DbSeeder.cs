using Microsoft.AspNetCore.Identity;
using PortfolioApi.Auth;

namespace PortfolioApi.Data;

// Vult de database bij het opstarten van de API met wat er altijd moet zijn:
//  1. de rollen Gast, Editor en Admin;
//  2. (optioneel) een Editor- en een Admin-gebruiker om lokaal mee te testen.
//
// De seeder is "idempotent": hij controleert eerst of iets al bestaat, dus je kunt
// de API zo vaak starten als je wilt zonder dubbele rollen of gebruikers.
//
// Wachtwoorden staan NIET in de code of in appsettings.json, maar komen uit
// user-secrets (zie README). Zonder die instellingen worden alleen de rollen aangemaakt.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        // De seeder draait buiten een HTTP-request. Scoped services (zoals RoleManager,
        // UserManager en de DbContext) halen we daarom uit een zelf aangemaakte scope.
        await using var scope = services.CreateAsyncScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

        await SeedRollenAsync(roleManager);

        await SeedGebruikerAsync(userManager, configuration, logger, "Seed:Editor", Roles.Editor);
        await SeedGebruikerAsync(userManager, configuration, logger, "Seed:Admin", Roles.Admin);
    }

    // Deel 1: rollen aanmaken via de RoleManager van Identity.
    // We geven geen Id mee: RoleManager maakt zelf een unieke Id (GUID) aan.
    // We zoeken een rol altijd op naam, niet op Id.
    private static async Task SeedRollenAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var rol in Roles.Alle)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }
    }

    // Deel 2: een testgebruiker aanmaken en aan een rol koppelen.
    // E-mail en wachtwoord komen uit de configuratie (user-secrets), bijv. Seed:Admin:Email.
    private static async Task SeedGebruikerAsync(
        UserManager<IdentityUser> userManager,
        IConfiguration configuration,
        ILogger logger,
        string sectie,
        string rol)
    {
        var email = configuration[$"{sectie}:Email"];
        var wachtwoord = configuration[$"{sectie}:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(wachtwoord))
        {
            logger.LogInformation("Geen {Sectie} ingesteld in user-secrets; er wordt geen {Rol}-gebruiker aangemaakt.", sectie, rol);
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };

            var result = await userManager.CreateAsync(user, wachtwoord);
            if (!result.Succeeded)
            {
                logger.LogWarning("{Rol}-gebruiker kon niet worden aangemaakt: {Fouten}",
                    rol, string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(user, rol))
        {
            // Precies één rol: eventuele andere rollen (bijv. Gast) eerst verwijderen.
            await userManager.RemoveFromRolesAsync(user, await userManager.GetRolesAsync(user));
            await userManager.AddToRoleAsync(user, rol);

            // Rol gewijzigd: een eventuele oude cookie van deze gebruiker wordt ongeldig.
            await userManager.UpdateSecurityStampAsync(user);
        }
    }
}
