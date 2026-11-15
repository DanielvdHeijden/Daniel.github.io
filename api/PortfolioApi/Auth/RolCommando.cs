using PortfolioApi.Services;

namespace PortfolioApi.Auth;

// Lokaal script om Editor of Admin toe te kennen, zonder wachtwoorden in de repository.
// Werkwijze: registreer eerst de gebruiker via POST /api/auth/register (wordt Gast),
// en voer daarna uit:  dotnet run -- assign-role <email> <Gast|Editor|Admin>
public static class RolCommando
{
    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        if (args.Length != 2)
        {
            Console.WriteLine("Gebruik: dotnet run -- assign-role <email> <Gast|Editor|Admin>");
            return 1;
        }

        var email = args[0];
        var rol = Roles.Alle.FirstOrDefault(r => r.Equals(args[1], StringComparison.OrdinalIgnoreCase));
        if (rol == null)
        {
            Console.WriteLine($"Onbekende rol '{args[1]}'. Kies uit: {string.Join(", ", Roles.Alle)}.");
            return 1;
        }

        using var scope = services.CreateScope();
        var rolService = scope.ServiceProvider.GetRequiredService<RolService>();

        var gebruiker = await rolService.KenRolToeAsync(email, rol);
        if (gebruiker == null)
        {
            Console.WriteLine($"Gebruiker '{email}' bestaat niet. Registreer eerst via POST /api/auth/register.");
            return 1;
        }

        Console.WriteLine($"{gebruiker.Email} heeft nu de rol: {string.Join(", ", gebruiker.Rollen)}.");
        Console.WriteLine("Let op: de gebruiker moet opnieuw inloggen.");
        return 0;
    }
}
