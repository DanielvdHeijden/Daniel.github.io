using Microsoft.AspNetCore.Identity;
using PortfolioApi.Auth;

namespace PortfolioApi.Data;

// Maakt bij het opstarten de rollen aan en, als user-secrets zijn ingesteld, een Editor en Admin.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        // Eigen scope, want de seeder draait buiten een HTTP-request.
        await using var scope = services.CreateAsyncScope();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

        await SeedRollenAsync(roleManager);

        await SeedGebruikerAsync(userManager, configuration, logger, "Seed:Editor", Roles.Editor);
        await SeedGebruikerAsync(userManager, configuration, logger, "Seed:Admin", Roles.Admin);
    }

    // Op naam; Identity maakt zelf de Id aan.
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

    // E-mail en wachtwoord uit user-secrets, bijv. Seed:Admin:Email.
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
            await userManager.RemoveFromRolesAsync(user, await userManager.GetRolesAsync(user));
            await userManager.AddToRoleAsync(user, rol);

            // Oude cookie ongeldig maken.
            await userManager.UpdateSecurityStampAsync(user);
        }
    }
}
