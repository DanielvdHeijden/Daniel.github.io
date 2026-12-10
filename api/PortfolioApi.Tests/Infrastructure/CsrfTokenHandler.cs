using System.Net.Http.Json;
using PortfolioApi.Auth;

namespace PortfolioApi.Tests.Infrastructure;

// Doet wat de React-app doet: vlak voor een schrijvend request een CSRF-token ophalen
// en dat in de header X-CSRF-TOKEN meesturen.
public class CsrfTokenHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var schrijvend = request.Method != HttpMethod.Get && request.Method != HttpMethod.Head;
        if (schrijvend && !request.Headers.Contains(CsrfBescherming.HeaderNaam))
        {
            // Via base.SendAsync, zodat ook de antiforgery-cookie in de cookie-opslag komt.
            var tokenRequest = new HttpRequestMessage(HttpMethod.Get, new Uri(request.RequestUri!, "/api/security/csrf"));
            using var tokenResponse = await base.SendAsync(tokenRequest, cancellationToken);
            tokenResponse.EnsureSuccessStatusCode();

            var body = await tokenResponse.Content.ReadFromJsonAsync<TokenBody>(cancellationToken);
            request.Headers.Add(CsrfBescherming.HeaderNaam, body!.Token);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private record TokenBody(string Token);
}
