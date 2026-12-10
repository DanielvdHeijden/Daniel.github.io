using Microsoft.AspNetCore.Antiforgery;

namespace PortfolioApi.Auth;

// CSRF-bescherming voor alle schrijvende requests van een ingelogde gebruiker.
// De browser stuurt de login-cookie automatisch mee, ook als een andere website het request start.
// Daarom moet de React-app bij POST/PUT/DELETE ook het antiforgery-token in de header X-CSRF-TOKEN meesturen.
// Het token haalt de frontend op bij GET /api/security/csrf (zie SecurityController).
public static class CsrfBescherming
{
    public const string HeaderNaam = "X-CSRF-TOKEN";
    public const string CookieNaam = "portfolio.csrf";

    public static IApplicationBuilder UseCsrfBescherming(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            // Alleen schrijvende requests van een ingelogde gebruiker. Zonder login geeft de
            // autorisatie daarna toch al 401/403; registreren en inloggen werken zonder cookie.
            var schrijvend = !HttpMethods.IsGet(context.Request.Method)
                             && !HttpMethods.IsHead(context.Request.Method)
                             && !HttpMethods.IsOptions(context.Request.Method);

            if (schrijvend && context.User.Identity?.IsAuthenticated == true)
            {
                var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
                if (!await antiforgery.IsRequestValidAsync(context))
                {
                    await Results.Problem(
                            statusCode: StatusCodes.Status400BadRequest,
                            title: "Ongeldig CSRF-token",
                            detail: $"Stuur bij schrijvende verzoeken het token van GET /api/security/csrf mee in de header {HeaderNaam}.")
                        .ExecuteAsync(context);
                    return;
                }
            }

            await next(context);
        });
    }
}
