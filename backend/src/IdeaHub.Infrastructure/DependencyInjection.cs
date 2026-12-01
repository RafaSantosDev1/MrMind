using IdeaHub.Application.Interfaces;
using IdeaHub.Infrastructure.Persistence;
using IdeaHub.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IdeaHub.Infrastructure;

/// <summary>
/// Registers EF Core persistence (SQLite for zero-cost local/single-node setups or PostgreSQL for cloud)
/// and repository implementations.
/// </summary>
public static class DependencyInjection
{
    public const string DefaultSqliteConnectionString = "Data Source=ideahub.dev.db";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"]?.Trim();
        var connectionString = configuration.GetConnectionString("DefaultConnection")?.Trim();

        var usePostgres = IsPostgresProvider(provider, connectionString);

        if (usePostgres)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection must be provided when Database:Provider is PostgreSQL.");
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
        }
        else
        {
            var sqliteConnection = string.IsNullOrWhiteSpace(connectionString)
                ? DefaultSqliteConnectionString
                : connectionString;

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(sqliteConnection));
        }

        services.AddScoped<IIdeaRepository, EfIdeaRepository>();

        return services;
    }

    internal static bool IsPostgresProvider(string? provider, string? connectionString)
    {
        if (string.Equals(provider, "PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(provider, "Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return false;
        }

        return connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase) ||
               connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
               connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);
    }
}
