using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.AiAssistant.Interfaces;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Application.Modules.Identity.Interfaces;
using StudyPulse.Infrastructure.BackgroundJobs;
using StudyPulse.Infrastructure.Identity;
using StudyPulse.Infrastructure.Integrations;
using StudyPulse.Infrastructure.Persistence;
using StudyPulse.Infrastructure.Persistence.Repositories;
using StudyPulse.Infrastructure.Persistence.Seed;
using StudyPulse.Infrastructure.Storage;

namespace StudyPulse.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration,
        bool registerBackgroundWorker = true)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            if (IsPostgreSql(configuration, connectionString))
            {
                var normalizedPg = NormalizePostgresConnectionString(connectionString);
                services.AddDbContext<PostgresAppDbContext>(options =>
                    options.UseNpgsql(normalizedPg, npgsql =>
                    {
                        npgsql.EnableRetryOnFailure(3);
                    }));

                services.AddScoped<AppDbContext>(sp => sp.GetRequiredService<PostgresAppDbContext>());
                services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<PostgresAppDbContext>());
            }
            else
            {
                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(connectionString, sql =>
                    {
                        sql.EnableRetryOnFailure(3);
                    }));

                services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
            }
        }
        else
        {
            services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        }

        services.AddScoped(typeof(IGenericRepository<>), typeof(EfGenericRepository<>));
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IAiService, MockAiService>();
        services.AddScoped<IPaymentService, MockPaymentService>();
        services.AddScoped<StudyPulseSeeder>();

        if (registerBackgroundWorker)
        {
            services.AddHostedService<ReminderBackgroundService>();
        }

        return services;
    }

    private static bool IsPostgreSql(IConfiguration configuration, string connectionString)
    {
        var provider = configuration["Database:Provider"];
        if (string.Equals(provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
            || connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePostgresConnectionString(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}
