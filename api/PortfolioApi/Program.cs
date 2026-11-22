using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Data;
using PortfolioApi.Errors;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Foutafhandeling: elke fout gaat als ProblemDetails (RFC 9457) naar de client,
// zodat een frontend altijd hetzelfde foutformaat krijgt (status, title, detail, traceId).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database: de connectionstring staat in appsettings.json
builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PortfolioDb")));

// Identity: gebruikers en rollen, opgeslagen via EF Core in dezelfde database.
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<PortfolioDbContext>();

// De authenticatiecookie. Een API stuurt geen redirect naar een loginpagina,
// maar antwoordt met 401 (niet aangemeld) of 403 (aangemeld, maar geen rechten).
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "portfolio.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// Bij elk request controleert Identity of de security stamp van de gebruiker nog klopt.
// Na een rolwijziging verandert die stamp, waardoor de oude cookie ongeldig wordt
// en de gebruiker opnieuw moet inloggen.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Autorisatieregels. Editor en Admin staan allebei expliciet in de schrijfregel.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Schrijven, policy => policy.RequireRole(Roles.Editor, Roles.Admin))
    .AddPolicy(Policies.Beheer, policy => policy.RequireRole(Roles.Admin));

// CORS voor de latere React-SPA: alleen de origins uit appsettings, mét cookies.
var spaOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(spaOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

// Services: per request wordt er één aangemaakt (dependency injection)
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<BlogpostService>();
builder.Services.AddScoped<RolService>();

var app = builder.Build();

// Lokaal commando om een rol toe te kennen, bijvoorbeeld:
//   dotnet run -- assign-role editor@example.com Editor
// De API start dan niet; het commando past alleen de database aan.
if (args.Length > 0 && args[0] == "assign-role")
{
    Environment.ExitCode = await RolCommando.RunAsync(app.Services, args[1..]);
    return;
}

// Onverwachte fouten opvangen (GlobalExceptionHandler) en lege foutresponses,
// zoals 401 en 403 van de cookie, ook een ProblemDetails-body geven.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Nodig zodat het testproject de API kan starten met WebApplicationFactory<Program>.
public partial class Program { }
