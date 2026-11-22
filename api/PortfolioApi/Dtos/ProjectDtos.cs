using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.Dtos;

// Uitvoer: wat de API terugstuurt bij GET.
public class ProjectDto
{
    public int Id { get; set; }
    public string Titel { get; set; } = "";
    public string Beschrijving { get; set; } = "";
    public string Categorie { get; set; } = "";
    public string? GitHubUrl { get; set; }
    public DateTime Datum { get; set; }
}

// Invoer voor POST: geen Id, die maakt de database zelf.
// Klopt de invoer niet, dan geeft [ApiController] automatisch 400 met per veld de fout.
public class ProjectCreateDto
{
    [Required(ErrorMessage = "Titel is verplicht.")]
    [StringLength(200, ErrorMessage = "Titel mag maximaal 200 tekens zijn.")]
    public string Titel { get; set; } = "";

    [Required(ErrorMessage = "Beschrijving is verplicht.")]
    public string Beschrijving { get; set; } = "";

    [Required(ErrorMessage = "Categorie is verplicht.")]
    [StringLength(100, ErrorMessage = "Categorie mag maximaal 100 tekens zijn.")]
    public string Categorie { get; set; } = "";

    [Url(ErrorMessage = "GitHubUrl moet een geldige URL zijn (bijv. https://github.com/...).")]
    public string? GitHubUrl { get; set; }

    // Nullable + Required: zonder datum volgt 400, in plaats van stilletjes 0001-01-01.
    [Required(ErrorMessage = "Datum is verplicht.")]
    public DateTime? Datum { get; set; }
}

// Invoer voor PUT: het Id staat in de URL. Zelfde regels als bij aanmaken.
public class ProjectUpdateDto : ProjectCreateDto
{
}
