using System.ComponentModel.DataAnnotations;

namespace PortfolioApi.Dtos;

// Uitvoer: wat de API terugstuurt bij GET.
public class BlogpostDto
{
    public int Id { get; set; }
    public string Titel { get; set; } = "";
    public string Inhoud { get; set; } = "";
    public DateTime Publicatiedatum { get; set; }
}

// Invoer voor POST. Ongeldige invoer geeft automatisch 400.
public class BlogpostCreateDto
{
    [Required(ErrorMessage = "Titel is verplicht.")]
    [StringLength(200, ErrorMessage = "Titel mag maximaal 200 tekens zijn.")]
    public string Titel { get; set; } = "";

    [Required(ErrorMessage = "Inhoud is verplicht.")]
    public string Inhoud { get; set; } = "";

    // Nullable, anders wordt een ontbrekende datum 0001-01-01.
    [Required(ErrorMessage = "Publicatiedatum is verplicht.")]
    public DateTime? Publicatiedatum { get; set; }
}

// Invoer voor PUT: zelfde regels als bij aanmaken.
public class BlogpostUpdateDto : BlogpostCreateDto
{
}
