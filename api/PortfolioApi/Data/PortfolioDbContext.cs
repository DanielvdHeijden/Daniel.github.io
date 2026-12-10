using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

// Via IdentityDbContext staan ook de Identity-tabellen (AspNetUsers, ...) in deze database.
// IDataProtectionKeyContext: de sleutels die de login-cookie beschermen staan ook hier,
// zodat een nieuwe API-container bestaande cookies nog kan lezen.
public class PortfolioDbContext : IdentityDbContext<IdentityUser>, IDataProtectionKeyContext
{
    public PortfolioDbContext(DbContextOptions<PortfolioDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Blogpost> Blogposts => Set<Blogpost>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Nodig voor de Identity-tabellen.
        base.OnModelCreating(builder);
    }
}
