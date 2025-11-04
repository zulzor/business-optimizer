using System;
using System.Text;

namespace BizOptimizer.Domain.Utilities;

public static class DatabaseUrlUtility
{
    public static bool IsMySql(string databaseUrl)
    {
        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            return false;
        }

        if (databaseUrl.Contains('=') && databaseUrl.Contains(';'))
        {
            return true;
        }

        return databaseUrl.StartsWith("mysql", StringComparison.OrdinalIgnoreCase);
    }

    public static string BuildMySqlConnectionString(string databaseUrl)
    {
        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            throw new InvalidOperationException("DATABASE_URL is not configured.");
        }

        if (databaseUrl.Contains('=') && databaseUrl.Contains(';') && !databaseUrl.StartsWith("mysql+mysqlconnector://", StringComparison.OrdinalIgnoreCase))
        {
            return databaseUrl;
        }

        var normalized = databaseUrl;
        if (databaseUrl.StartsWith("mysql+mysqlconnector://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "mysql://" + databaseUrl.Substring("mysql+mysqlconnector://".Length);
        }

        if (!normalized.StartsWith("mysql://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported DATABASE_URL format: {databaseUrl}");
        }

        var uri = new Uri(normalized);
        var builder = new StringBuilder();

        var host = uri.Host;
        var port = uri.IsDefaultPort ? 3306 : uri.Port;
        var database = uri.AbsolutePath.Trim('/');

        if (string.IsNullOrWhiteSpace(database))
        {
            throw new InvalidOperationException("DATABASE_URL must include a database name.");
        }

        builder.Append($"Server={host};Port={port};Database={database};TreatTinyAsBoolean=false;AllowZeroDateTime=True;ConvertZeroDateTime=True;");

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var parts = uri.UserInfo.Split(':', 2);
            builder.Append($"User ID={Uri.UnescapeDataString(parts[0])};");
            if (parts.Length > 1)
            {
                var password = Uri.UnescapeDataString(parts[1]);
                if (!string.IsNullOrEmpty(password))
                {
                    builder.Append($"Password={password};");
                }
            }
        }

        var query = uri.Query;
        if (!string.IsNullOrWhiteSpace(query))
        {
            foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(kv[0]);
                var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : string.Empty;
                builder.Append($"{key}={value};");
            }
        }

        return builder.ToString();
    }

    public static (string Host, int Port, string Database, string? UserId) ParseMySqlEndpoint(string databaseUrl)
    {
        var normalized = databaseUrl;
        if (databaseUrl.StartsWith("mysql+mysqlconnector://", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "mysql://" + databaseUrl.Substring("mysql+mysqlconnector://".Length);
        }

        if (!normalized.StartsWith("mysql://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported DATABASE_URL format: {databaseUrl}");
        }

        var uri = new Uri(normalized);
        var userId = !string.IsNullOrEmpty(uri.UserInfo)
            ? Uri.UnescapeDataString(uri.UserInfo.Split(':', 2)[0])
            : null;

        return (uri.Host, uri.IsDefaultPort ? 3306 : uri.Port, uri.AbsolutePath.Trim('/'), userId);
    }

    public static string BuildDisplayName(string databaseUrl)
    {
        var (host, port, database, userId) = ParseMySqlEndpoint(databaseUrl);
        var login = string.IsNullOrWhiteSpace(userId) ? "anonymous" : userId;
        return $"MySQL {login}@{host}:{port}/{database}";
    }
}
