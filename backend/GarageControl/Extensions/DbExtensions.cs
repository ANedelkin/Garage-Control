using Microsoft.EntityFrameworkCore;
using GarageControl.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using GarageControl.Core.Services.Jobs;
using GarageControl.Infrastructure.Data.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace GarageControl.Extensions
{
    public static class DbExtensions
    {
        public static IServiceCollection AddApplicationDbContext(this IServiceCollection services, IConfiguration configuration)
        {
            var rawConnectionString = ResolveConnectionString(configuration);
            var connectionString = NormalizeConnectionString(rawConnectionString);

            services.AddDbContext<GarageControlDbContext>(options =>
            {
                options.UseNpgsql(connectionString);
            });

            return services;
        }

        private static string ResolveConnectionString(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                return connectionString;
            }

            var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
            if (!string.IsNullOrWhiteSpace(databaseUrl))
            {
                return databaseUrl;
            }

            var host = Environment.GetEnvironmentVariable("PGHOST")
                ?? Environment.GetEnvironmentVariable("POSTGRES_HOST")
                ?? Environment.GetEnvironmentVariable("DB_HOST");
            var port = Environment.GetEnvironmentVariable("PGPORT")
                ?? Environment.GetEnvironmentVariable("POSTGRES_PORT")
                ?? Environment.GetEnvironmentVariable("DB_PORT")
                ?? "5432";
            var database = Environment.GetEnvironmentVariable("PGDATABASE")
                ?? Environment.GetEnvironmentVariable("POSTGRES_DB")
                ?? Environment.GetEnvironmentVariable("DB_NAME")
                ?? "garagecontrol";
            var username = Environment.GetEnvironmentVariable("PGUSER")
                ?? Environment.GetEnvironmentVariable("POSTGRES_USER")
                ?? Environment.GetEnvironmentVariable("DB_USER")
                ?? "postgres";
            var password = Environment.GetEnvironmentVariable("PGPASSWORD")
                ?? Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")
                ?? Environment.GetEnvironmentVariable("DB_PASSWORD")
                ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(host))
            {
                var sanitized = SanitizeHostValue(host);
                var finalHost = sanitized.Host ?? host;
                var finalPort = sanitized.Port is int p ? p.ToString() : port;

                return $"Host={finalHost};Port={finalPort};Database={database};Username={username};Password={password};Ssl Mode=Require;Trust Server Certificate=true";
            }

            throw new InvalidOperationException("No database connection string configured.");
        }

        public static string NormalizeConnectionString(string rawConnectionString)
        {
            if (string.IsNullOrWhiteSpace(rawConnectionString))
            {
                throw new ArgumentException("Database connection string cannot be empty.", nameof(rawConnectionString));
            }

            var trimmedConnectionString = rawConnectionString.Trim();
            if (trimmedConnectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase) ||
                trimmedConnectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase) ||
                trimmedConnectionString.Contains("Username=", StringComparison.OrdinalIgnoreCase) ||
                trimmedConnectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
            {
                return NormalizeKeywordConnectionString(trimmedConnectionString);
            }

            var uri = TryParseUri(trimmedConnectionString);
            if (uri is null)
            {
                return trimmedConnectionString;
            }

            var userInfo = uri.UserInfo.Split(':', 2);
            var username = Uri.UnescapeDataString(userInfo[0]);
            var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
            var database = uri.AbsolutePath.TrimStart('/');
            var port = uri.Port == -1 ? 5432 : uri.Port;
            var sslMode = ResolveSslMode(uri.Query);

            return $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};Ssl Mode={sslMode};Trust Server Certificate=true";
        }

        private static string NormalizeKeywordConnectionString(string connectionString)
        {
            var segments = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var normalizedSegments = new List<string>();
            var hasPort = false;

            foreach (var segment in segments)
            {
                var separatorIndex = segment.IndexOf('=');
                if (separatorIndex < 0)
                {
                    normalizedSegments.Add(segment);
                    continue;
                }

                var key = segment[..separatorIndex].Trim();
                var value = segment[(separatorIndex + 1)..].Trim();

                if (string.Equals(key, "Host", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(key, "Server", StringComparison.OrdinalIgnoreCase))
                {
                    var sanitizedHost = SanitizeHostValue(value);
                    normalizedSegments.Add($"Host={sanitizedHost.Host}");

                    if (sanitizedHost.Port is int hostPort)
                    {
                        normalizedSegments.Add($"Port={hostPort}");
                        hasPort = true;
                    }
                }
                else if (string.Equals(key, "Port", StringComparison.OrdinalIgnoreCase))
                {
                    normalizedSegments.Add($"Port={value}");
                    hasPort = true;
                }
                else
                {
                    normalizedSegments.Add(segment);
                }
            }

            if (!hasPort)
            {
                normalizedSegments.Add("Port=5432");
            }

            return string.Join(";", normalizedSegments);
        }

        private static (string Host, int? Port) SanitizeHostValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return (value, null);
            }

            var trimmedValue = value.Trim();
            if (trimmedValue.Length >= 2 &&
                ((trimmedValue[0] == '"' && trimmedValue[^1] == '"') ||
                 (trimmedValue[0] == '\'' && trimmedValue[^1] == '\'')))
            {
                trimmedValue = trimmedValue[1..^1];
            }

            var uri = TryParseUri(trimmedValue);
            if (uri is null)
            {
                return (trimmedValue, null);
            }

            return (uri.Host, uri.Port >= 0 ? uri.Port : null);
        }

        private static Uri? TryParseUri(string value)
        {
            if (value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("tcp://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return new Uri(value);
            }

            return null;
        }

        private static string ResolveSslMode(string query)
        {
            if (query.Contains("sslmode=disable", StringComparison.OrdinalIgnoreCase))
            {
                return "Disable";
            }

            if (query.Contains("sslmode=prefer", StringComparison.OrdinalIgnoreCase))
            {
                return "Prefer";
            }

            if (query.Contains("sslmode=allow", StringComparison.OrdinalIgnoreCase))
            {
                return "Allow";
            }

            if (query.Contains("sslmode=verify-ca", StringComparison.OrdinalIgnoreCase))
            {
                return "VerifyCA";
            }

            if (query.Contains("sslmode=verify-full", StringComparison.OrdinalIgnoreCase))
            {
                return "VerifyFull";
            }

            return "Require";
        }
    }
}
