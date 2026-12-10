using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Data;
using PortfolioApi.Errors;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Connectionstring: lokaal LocalDB uit appsettings.json; in Docker en Azure uit een
// omgevingsvariabele (ConnectionStrings__PortfolioDb), zodat er geen wachtwoord in Git staat.
// Retry: Azure SQL (serverless) kan even nodig hebben om op te starten na een pauze.
builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("PortfolioDb"),
        sql => sql.EnableRetryOnFailure()));

// Identity met de standaardroutes (zie MapIdentityApi hieronder) en rollen.
builder.Services
    .AddIdentityApiEndpoints<IdentityUser>(options =>
    {   
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<PortfolioDbContext>();

// Cookie bij inloggen met ?useCookies=true.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "portfolio.auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Alleen via HTTPS meesturen. Browsers maken een uitzondering voor http://localhost.
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// De sleutels die de login-cookie versleutelen in de database bewaren. Zo blijft een
// gebruiker ingelogd als Azure een nieuwe API-container start.
builder.Services.AddDataProtection()
    .SetApplicationName("PortfolioApi")
    .PersistKeysToDbContext<PortfolioDbContext>();

// CSRF-bescherming (zie Auth/CsrfBescherming.cs). De cookie is HttpOnly;
// Secure zodra het request via HTTPS binnenkomt (in Azure altijd).
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = CsrfBescherming.HeaderNaam;
    options.Cookie.Name = CsrfBescherming.CookieNaam;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Na een rolwijziging is de oude cookie meteen ongeldig (opnieuw inloggen).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Editor én Admin mogen schrijven.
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

// Services: één per request (dependency injection)
builder.Services.AddScoped<ProjectService>();
builder.Services.AddScoped<BlogpostService>();
builder.Services.AddScoped<RolService>();

var app = builder.Build();

// In Azure eindigt HTTPS bij de ingress; daarachter gaat het verkeer intern via HTTP.
// Met deze instelling weet de API dat de browser wél HTTPS gebruikt (voor de Secure-cookies).
if (app.Configuration.GetValue<bool>("ReverseProxy:TlsTerminatedByIngress"))
{
    app.Use((context, next) =>
    {
        context.Request.Scheme = "https";
        return next(context);
    });
}

// Rollen en lokale testgebruikers aanmaken.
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
app.UseCsrfBescherming();
app.UseAuthorization();

// Identity-routes (register, login, ...). Nieuwe gebruikers worden Gast.
app.MapGroup("/api/auth")
    .MapIdentityApi<IdentityUser>()
    .GeefNieuweGebruikersRolGast();

app.MapControllers();

app.Run();

// Nodig voor WebApplicationFactory in de tests.
public partial class Program { }
