using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;

namespace PortfolioApi.Auth;

// De registratieroute van Identity geeft geen rol. Dit filter maakt nieuwe gebruikers Gast.
public static class GastRolFilter
{
    public static TBuilder GeefNieuweGebruikersRolGast<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        return builder.AddEndpointFilter(async (context, next) =>
        {
            var result = await next(context);

            // Alleen de registratieroute heeft een RegisterRequest.
            var request = context.Arguments.OfType<RegisterRequest>().FirstOrDefault();
            if (request == null) return result;

            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
            var user = await userManager.FindByEmailAsync(request.Email);

            // Alleen een nieuwe gebruiker zonder rol wordt Gast.
            if (user != null && (await userManager.GetRolesAsync(user)).Count == 0)
            {
                await userManager.AddToRoleAsync(user, Roles.Gast);
            }

            return result;
        });
    }
}
