using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace PortfolioApi.Errors;

// Vangt elke fout op die nergens anders is afgehandeld (bijv. de database is onbereikbaar).
// De fout wordt gelogd voor de ontwikkelaar, maar de client krijgt alleen een nette
// ProblemDetails-response terug: geen stacktrace, SQL of andere interne details.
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

        // Per soort fout de juiste statuscode en een begrijpelijke melding kiezen.
        var (status, title, detail) = exception switch
        {
            // Fout in het verzoek zelf, bijv. ongeldige JSON bij de Identity-routes (/login, /register).
            // Dat is een fout van de client (400), geen serverfout.
            BadHttpRequestException badRequest => (badRequest.StatusCode,
                "Ongeldig verzoek",
                "Het verzoek kon niet worden gelezen. Controleer of de JSON geldig is (let op komma's en aanhalingstekens)."),

            // Iemand anders heeft het item tussendoor gewijzigd of verwijderd.
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Conflict bij opslaan",
                "Het item is intussen gewijzigd of verwijderd. Haal het opnieuw op en probeer het nog eens."),

            // Opslaan in de database is mislukt.
            DbUpdateException => (StatusCodes.Status500InternalServerError,
                "Opslaan mislukt",
                "De gegevens konden niet worden opgeslagen. Probeer het later opnieuw."),

            // Alle andere fouten.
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
