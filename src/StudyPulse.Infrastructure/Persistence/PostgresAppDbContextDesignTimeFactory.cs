using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StudyPulse.Infrastructure.Persistence;

/// <summary>
/// Yalnızca tasarım zamanında (dotnet ef migrations) PostgreSQL migration üretmek için kullanılır.
/// </summary>
public sealed class PostgresAppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PostgresAppDbContext>
{
    public PostgresAppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("STUDYPULSE_PG_DESIGN_CONN")
            ?? "Host=localhost;Port=5432;Database=studypulse_design;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<PostgresAppDbContext>();
        optionsBuilder.UseNpgsql(connectionString);
        return new PostgresAppDbContext(optionsBuilder.Options);
    }
}
