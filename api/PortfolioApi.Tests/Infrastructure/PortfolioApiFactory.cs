using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using PortfolioApi.Data;
using PortfolioApi.Dtos;
using PortfolioApi.Models;

namespace PortfolioApi.Tests.Infrastructure;

// Start de echte API in het geheugen, met een eigen SQLite-testdatabase in plaats van LocalDB.
public class PortfolioApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // De in-memory database bestaat zolang de verbinding openstaat.
        if (_connection.State != System.Data.ConnectionState.Open)
        {
            _connection.Open();

            // Tabellen vóór het starten aanmaken, want de seeder heeft ze direct nodig.
            var options = new DbContextOptionsBuilder<PortfolioDbContext>().UseSqlite(_connection).Options;
            using var db = new PortfolioDbContext(options);
            db.Database.EnsureCreated();
        }

        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // SQL Server vervangen door de testdatabase.
            services.RemoveAll<DbContextOptions<PortfolioDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<PortfolioDbContext>>();

            services.AddDbContext<PortfolioDbContext>(options => options.UseSqlite(_connection));
        });
    }

    // Bewaart cookies zoals een browser en stuurt bij schrijvende requests een CSRF-token mee,
    // net als de React-app. Geen redirect-handler: redirects worden dus niet gevolgd.
    public HttpClient MaakClient() =>
        CreateDefaultClient(new Uri("https://localhost"), new CsrfTokenHandler(), new CookieContainerHandler());

    // Bewaart cookies, maar stuurt géén CSRF-token mee (om de CSRF-controle te testen).
    public HttpClient MaakClientZonderCsrfToken() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    // Willekeurig, zodat er geen vaste wachtwoorden in de repository staan.
    public static string NieuwWachtwoord() => $"Test-{Guid.NewGuid():N}aA1!";

    public static string NieuwEmail() => $"test-{Guid.NewGuid():N}@example.com";

    public async Task<(string Email, string Wachtwoord)> MaakGebruikerAsync(string rol)
    {
        var email = NieuwEmail();
        var wachtwoord = NieuwWachtwoord();

        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var user = new IdentityUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user, wachtwoord);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, rol);
        return (email, wachtwoord);
    }

    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string wachtwoord) =>
        client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password = wachtwoord });

    // Client die als gebruiker met deze rol is ingelogd.
    public async Task<HttpClient> MaakIngelogdeClientAsync(string rol)
    {
        var (email, wachtwoord) = await MaakGebruikerAsync(rol);
        var client = MaakClient();

        var response = await LoginAsync(client, email, wachtwoord);
        response.EnsureSuccessStatusCode();

        return client;
    }

    // Testdata direct in de database, los van de route die getest wordt.
    public async Task<Project> VoegProjectToeAsync(string titel = "Bestaand project")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();

        var project = new Project
        {
            Titel = titel,
            Beschrijving = "Beschrijving van " + titel,
            Categorie = "School",
            GitHubUrl = "https://github.com/voorbeeld/repo",
            Datum = new DateTime(2026, 1, 15)
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return project;
    }

    public async Task<Blogpost> VoegBlogpostToeAsync(string titel = "Bestaande blogpost")
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();

        var blogpost = new Blogpost
        {
            Titel = titel,
            Inhoud = "Inhoud van " + titel,
            Publicatiedatum = new DateTime(2026, 2, 1)
        };
        db.Blogposts.Add(blogpost);
        await db.SaveChangesAsync();
        return blogpost;
    }

    // Om te controleren wat POST/PUT/DELETE echt hebben gedaan.
    public async Task<T> MetDatabaseAsync<T>(Func<PortfolioDbContext, Task<T>> actie)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();
        return await actie(db);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
