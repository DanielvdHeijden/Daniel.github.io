using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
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
        // Identity zijn eigen tabellen laten configureren. Zonder deze regel krijg je een fout.
        base.OnModelCreating(builder);

        // De rollen Gast, Editor en Admin staan hier bewust niet: die maakt DbSeeder aan
        // met de RoleManager van Identity wanneer de API start.
    }
}
