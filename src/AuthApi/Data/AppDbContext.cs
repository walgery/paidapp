using AuthApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();
    public DbSet<ActivationCode> ActivationCodes => Set<ActivationCode>();
    public DbSet<LicenseGrant> LicenseGrants => Set<LicenseGrant>();
    public DbSet<UserDevice> UserDevices => Set<UserDevice>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Email)
            .IsUnique();

        modelBuilder.Entity<ActivationCode>()
            .HasIndex(x => x.CodeHash)
            .IsUnique();

        modelBuilder.Entity<UserDevice>()
            .HasIndex(x => new { x.UserId, x.InstallationId })
            .IsUnique();

        modelBuilder.Entity<UserSession>()
            .HasIndex(x => x.UserId);

        modelBuilder.Entity<LicenseGrant>()
            .HasIndex(x => x.UserId);
    }
}
