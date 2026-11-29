using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Data;
using PortfolioApi.Errors;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database: de connectionstring staat in appsettings.json
builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("PortfolioDb")));

// Identity framework: gebruikers en rollen, opgeslagen via EF Core in dezelfde database.
// AddIdentityApiEndpoints levert de standaardroutes (register, login, ...) die we
// hieronder met MapIdentityApi koppelen. AddRoles zet rollen aan.
builder.Services
    .AddIdentityApiEndpoints<IdentityUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<PortfolioDbContext>();

// De authenticatiecookie (bij inloggen met ?useCookies=true).
// Een API stuurt geen redirect naar een loginpagina: .NET 10 geeft voor API-routes
// zelf 401 (niet aangemeld) of 403 (aangemeld, maar geen rechten).
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "portfolio.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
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

// alleen de origins uit appsettings, mét cookies.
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

// Rollen (en eventueel lokale Editor/Admin-testgebruikers) in de database zetten.
await DbSeeder.SeedAsync(app.Services);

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

// De standaardroutes van het Identity framework onder /api/auth:
// POST /api/auth/register, POST /api/auth/login?useCookies=true, GET /api/auth/manage/info, ...
// Na registratie krijgt de nieuwe gebruiker de rol Gast (zie Auth/GastRolFilter.cs).
app.MapGroup("/api/auth")
    .MapIdentityApi<IdentityUser>()
    .GeefNieuweGebruikersRolGast();

app.MapControllers();

app.Run();

// Nodig zodat het testproject de API kan starten met WebApplicationFactory<Program>.
public partial class Program { }
