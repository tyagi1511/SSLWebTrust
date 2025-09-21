using AuthSolution.Domain.Entities;
using AuthSolution.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuthSolution.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RevokedJwt> RevokedJwts => Set<RevokedJwt>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<RefreshToken>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.UserId, x.Token }).IsUnique();
            b.Property(x => x.Token).IsRequired();
        });

        builder.Entity<RevokedJwt>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.Jti).IsUnique();
            b.Property(x => x.Jti).IsRequired();
        });

        builder.Entity<UserSession>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.UserId, x.LoginAt });
        });
    }
}
