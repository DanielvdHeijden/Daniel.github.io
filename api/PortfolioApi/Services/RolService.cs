using Microsoft.AspNetCore.Identity;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;

namespace PortfolioApi.Services;

// Rollen toekennen aan een bestaande gebruiker.
// Gebruikt door de beheerroute én door het lokale commando "dotnet run -- assign-role".
public class RolService
{
    private readonly UserManager<IdentityUser> _userManager;

    public RolService(UserManager<IdentityUser> userManager)
    {
        _userManager = userManager;
    }

    // Vervangt de rollen van de gebruiker door precies deze ene rol.
    // Geeft null terug als de gebruiker niet bestaat.
    public async Task<GebruikerDto?> KenRolToeAsync(string email, string rol)
    {
        if (!Roles.Alle.Contains(rol))
            throw new ArgumentException($"Onbekende rol '{rol}'. Kies uit: {string.Join(", ", Roles.Alle)}.");

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return null;

        var huidig = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, huidig);
        await _userManager.AddToRoleAsync(user, rol);

        // Nieuwe security stamp: bestaande cookies van deze gebruiker worden ongeldig,
        // dus na een rolwijziging moet de gebruiker opnieuw inloggen.
        await _userManager.UpdateSecurityStampAsync(user);

        return new GebruikerDto
        {
            Id = user.Id,
            Email = user.Email ?? "",
            Rollen = (await _userManager.GetRolesAsync(user)).ToList()
        };
    }
}
