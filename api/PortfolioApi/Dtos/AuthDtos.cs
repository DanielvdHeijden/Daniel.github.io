using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.Dtos;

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
