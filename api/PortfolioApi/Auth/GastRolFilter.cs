using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;

namespace PortfolioApi.Auth;

// De registratieroute van het Identity framework (POST /api/auth/register) maakt wel een
// gebruiker aan, maar geeft hem geen rol. De opdracht vraagt dat iedere nieuwe gebruiker
// de rol Gast krijgt. Dit endpoint filter draait ná de Identity-route en kent dan Gast toe.
//
// Zo gebruiken we de standaardroutes van het framework en schrijven we geen eigen
// registratie meer; we voegen alleen deze ene stap toe.
public static class GastRolFilter
{
    public static TBuilder GeefNieuweGebruikersRolGast<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            // Eerst de normale Identity-route laten draaien (bijv. registreren of inloggen).
            var result = await next(context);

            // Alleen de registratieroute heeft een RegisterRequest als argument.
            var request = context.Arguments.OfType<RegisterRequest>().FirstOrDefault();
            if (request == null) return result;

            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
            var user = await userManager.FindByEmailAsync(request.Email);

            // Is de gebruiker net aangemaakt (en heeft hij nog geen rol), dan wordt hij Gast.
            // Een mislukte registratie (bijv. e-mail bestaat al) verandert dus niets.
            if (user != null && (await userManager.GetRolesAsync(user)).Count == 0)
            {
                await userManager.AddToRoleAsync(user, Roles.Gast);
            }

            return result;
        });
    }
}
