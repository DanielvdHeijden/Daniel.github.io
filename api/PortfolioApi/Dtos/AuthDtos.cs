using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.Dtos;

// Invoer voor registratie. Er is bewust géén veld voor een rol:
// via de publieke registratie kan niemand zichzelf Editor of Admin maken.
public class RegisterDto
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Wachtwoord { get; set; } = "";
}

// Invoer voor login.
public class LoginDto
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required] public string Wachtwoord { get; set; } = "";
}

// Invoer voor de beheerroute: welke gebruiker Editor wordt.
public class RolToekennenDto
{
    [Required, EmailAddress] public string Email { get; set; } = "";
}

// Uitvoer: gegevens van een gebruiker (nooit het wachtwoord of de hash).
public class GebruikerDto
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public List<string> Rollen { get; set; } = [];
}
