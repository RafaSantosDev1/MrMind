using IdeaHub.Application.Interfaces;
using IdeaHub.Infrastructure.Persistence;
using IdeaHub.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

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
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = configuration["DATABASE_URL"]?.Trim();
        }

        var usePostgres = IsPostgresProvider(provider, connectionString);

        if (usePostgres)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:DefaultConnection (or DATABASE_URL) must be provided when Database:Provider is PostgreSQL.");
            }

            var npgsqlConnectionString = NormalizePostgresConnectionString(connectionString);
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(npgsqlConnectionString));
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

    public static string NormalizePostgresConnectionString(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var separatorIndex = uri.UserInfo.IndexOf(':');
            if (separatorIndex >= 0)
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo[..separatorIndex]);
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(separatorIndex + 1)..]);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        var hasExplicitSslMode = false;
        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            var queryParts = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in queryParts)
            {
                var kv = part.Split('=', 2);
                var key = Uri.UnescapeDataString(kv[0]).Trim();
                var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]).Trim() : string.Empty;

                if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase) &&
                    Enum.TryParse<SslMode>(value, ignoreCase: true, out var sslMode))
                {
                    builder.SslMode = sslMode;
                    hasExplicitSslMode = true;
                }
            }
        }

        if (!hasExplicitSslMode &&
            !uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            !uri.Host.Equals("127.0.0.1", StringComparison.Ordinal))
        {
            builder.SslMode = SslMode.Require;
        }

        return builder.ConnectionString;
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
