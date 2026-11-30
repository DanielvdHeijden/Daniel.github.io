using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PortfolioApi.Errors;

// Vangt onafgehandelde fouten op: loggen, en de client krijgt een nette melding zonder interne details.
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetails;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails)
    {
        _logger = logger;
        _problemDetails = problemDetails;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Onverwachte fout bij {Method} {Path}",
            context.Request.Method, context.Request.Path);

        var (status, title, detail) = exception switch
        {
            // Bijv. ongeldige JSON bij /login of /register: fout van de client.
            BadHttpRequestException badRequest => (badRequest.StatusCode,
                "Ongeldig verzoek",
                "Het verzoek kon niet worden gelezen. Controleer of de JSON geldig is (let op komma's en aanhalingstekens)."),

            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Conflict bij opslaan",
                "Het item is intussen gewijzigd of verwijderd. Haal het opnieuw op en probeer het nog eens."),

            DbUpdateException => (StatusCodes.Status500InternalServerError,
                "Opslaan mislukt",
                "De gegevens konden niet worden opgeslagen. Probeer het later opnieuw."),

            _ => (StatusCodes.Status500InternalServerError,
                "Er ging iets mis op de server",
                "Er is een onverwachte fout opgetreden. Probeer het later opnieuw.")
        };

        context.Response.StatusCode = status;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            }
        });
    }
}
