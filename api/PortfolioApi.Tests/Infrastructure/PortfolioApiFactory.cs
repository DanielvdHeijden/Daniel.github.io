using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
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

// Start de echte API (zelfde Program.cs, controllers, Identity en autorisatie) in het geheugen.
// Alleen de database wordt vervangen: een SQLite in-memory database per factory,
// zodat de tests nooit de gewone LocalDB-database aanraken.
public class PortfolioApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Een in-memory SQLite-database bestaat zolang de verbinding openstaat.
        if (_connection.State != System.Data.ConnectionState.Open)
        {
            _connection.Open();

            // Tabellen meteen aanmaken, vóórdat de API start: DbSeeder in Program.cs
            // zet bij het opstarten de rollen in de database en heeft de tabellen dan al nodig.
            var options = new DbContextOptionsBuilder<PortfolioDbContext>().UseSqlite(_connection).Options;
            using var db = new PortfolioDbContext(options);
            db.Database.EnsureCreated();
        }

        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // De SQL Server-registratie uit Program.cs verwijderen...
            services.RemoveAll<DbContextOptions<PortfolioDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<PortfolioDbContext>>();

            // ...en vervangen door de geïsoleerde testdatabase.
            services.AddDbContext<PortfolioDbContext>(options => options.UseSqlite(_connection));
        });
    }

    // Client die cookies bewaart (zoals een browser) en geen redirects volgt,
    // zodat we de echte statuscodes 401/403 zien.
    public HttpClient MaakClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    // Willekeurig testwachtwoord: er staan geen vaste wachtwoorden in de repository.
    public static string NieuwWachtwoord() => $"Test-{Guid.NewGuid():N}aA1!";

    public static string NieuwEmail() => $"test-{Guid.NewGuid():N}@example.com";

    // Maakt direct in de testdatabase een gebruiker met de opgegeven rol.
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

    // Logt in via de loginroute van het Identity framework, met een cookie i.p.v. een token.
    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string wachtwoord) =>
        client.PostAsJsonAsync("/api/auth/login?useCookies=true", new { email, password = wachtwoord });

    // Maakt een gebruiker met de rol en logt via de echte HTTP-loginroute in.
    // De client die terugkomt, heeft de authenticatiecookie.
    public async Task<HttpClient> MaakIngelogdeClientAsync(string rol)
    {
        var (email, wachtwoord) = await MaakGebruikerAsync(rol);
        var client = MaakClient();

        var response = await LoginAsync(client, email, wachtwoord);
        response.EnsureSuccessStatusCode();

        return client;
    }

    // Testdata rechtstreeks in de database zetten (Arrange), los van de route die getest wordt.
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

    // Leest de database direct uit, om te controleren wat POST/PUT/DELETE echt hebben gedaan.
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
