using CARManagement.Infrastructure.Identity;
using CARManagement.Domain.Modules.CARs;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CARManagement.Infrastructure.Persistence;

public sealed class CARDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public CARDbContext(DbContextOptions<CARDbContext> options) : base(options) { }
    public DbSet<CARRequest> CARRequests => Set<CARRequest>();
    public DbSet<AuthenticationSession> AuthenticationSessions => Set<AuthenticationSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CARDbContext).Assembly);
        modelBuilder.Entity<AppUser>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");
        modelBuilder.Entity<AuthenticationSession>(entity =>
        {
            entity.ToTable("AuthenticationSessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.RefreshTokenHash).HasMaxLength(64).IsRequired();
            entity.Property(session => session.IpAddress).HasMaxLength(45);
            entity.Property(session => session.UserAgent).HasMaxLength(512);
            entity.Property(session => session.RowVersion).IsRowVersion();
            entity.HasIndex(session => session.RefreshTokenHash).IsUnique();
            entity.HasIndex(session => new { session.UserId, session.ExpiresAt });
            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
