using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Auth;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

// De verbinding tussen de code en SQL Server.
// Elke DbSet wordt een tabel in de database.
// Door te erven van IdentityDbContext komen ook de Identity-tabellen
// (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) in dezelfde database.
public class PortfolioDbContext : IdentityDbContext<IdentityUser>
{
    public PortfolioDbContext(DbContextOptions<PortfolioDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Blogpost> Blogposts => Set<Blogpost>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Eerst Identity zijn eigen tabellen laten configureren.
        base.OnModelCreating(builder);

        // De drie rollen worden via de migratie aangemaakt (seed data).
        // Vaste Id's en ConcurrencyStamps, anders maakt EF bij elke migratie een wijziging.
        builder.Entity<IdentityRole>().HasData(
            MaakRol("8d4c5a3e-1f0b-4c7e-9a51-0a1b2c3d4e01", Auth.Roles.Gast),
            MaakRol("8d4c5a3e-1f0b-4c7e-9a51-0a1b2c3d4e02", Auth.Roles.Editor),
            MaakRol("8d4c5a3e-1f0b-4c7e-9a51-0a1b2c3d4e03", Auth.Roles.Admin));
    }

    private static IdentityRole MaakRol(string id, string naam) => new()
    {
        Id = id,
        Name = naam,
        NormalizedName = naam.ToUpperInvariant(),
        ConcurrencyStamp = id
    };
}
