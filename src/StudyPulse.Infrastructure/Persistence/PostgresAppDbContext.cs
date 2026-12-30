using Microsoft.EntityFrameworkCore;
using StudyPulse.Domain.Entities.Identity;

namespace StudyPulse.Infrastructure.Persistence;

/// <summary>
/// PostgreSQL (Neon / Supabase / Render) veritabanı sağlayıcısı için AppDbContext türevi.
/// </summary>
public sealed class PostgresAppDbContext : AppDbContext
{
    public PostgresAppDbContext(DbContextOptions<PostgresAppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>()
            .HasIndex(x => x.InviteCode)
            .IsUnique()
            .HasFilter("\"InviteCode\" IS NOT NULL");
    }
}
