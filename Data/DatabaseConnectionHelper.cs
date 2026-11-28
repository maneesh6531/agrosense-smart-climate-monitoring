using Npgsql;

namespace ClimateMonitoringSystem.Data;

public static class DatabaseConnectionHelper
{
    public static void LoadDotEnvIfPresent()
    {
        var candidatePaths = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), ".env"),
            Path.Combine(AppContext.BaseDirectory, ".env")
        };

        foreach (var filePath in candidatePaths)
        {
            if (File.Exists(filePath))
            {
                try
                {
                    foreach (var line in File.ReadAllLines(filePath))
                    {
                        var trimmed = line.Trim();
                        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#')) continue;
                        var eqIdx = trimmed.IndexOf('=');
                        if (eqIdx > 0)
                        {
                            var key = trimmed.Substring(0, eqIdx).Trim();
                            var val = trimmed.Substring(eqIdx + 1).Trim().Trim('"', '\'');
                            if (!string.IsNullOrEmpty(key) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                            {
                                Environment.SetEnvironmentVariable(key, val);
                            }
                        }
                    }
                }
                catch { }
                break;
            }
        }
    }

    public static string? GetSupabaseConnectionString(IConfiguration? configuration = null)
    {
        var raw = Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION");
        if (string.IsNullOrWhiteSpace(raw) && configuration != null)
        {
            raw = configuration["SUPABASE_DB_CONNECTION"] ?? configuration.GetConnectionString("DefaultConnection");
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return NormalizeConnectionString(raw.Trim());
    }

    public static string NormalizeConnectionString(string rawConnectionString)
    {
        NpgsqlConnectionStringBuilder builder;

        if (rawConnectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            rawConnectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(rawConnectionString);
            var userInfoParts = uri.UserInfo.Split(':', 2);
            var username = userInfoParts.Length > 0 ? Uri.UnescapeDataString(userInfoParts[0]) : string.Empty;
            var password = userInfoParts.Length > 1 ? Uri.UnescapeDataString(userInfoParts[1]) : string.Empty;
            var database = uri.AbsolutePath.TrimStart('/');

            builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = string.IsNullOrWhiteSpace(database) ? "postgres" : database,
                Username = username,
                Password = password,
                SslMode = SslMode.Require
            };
        }
        else
        {
            builder = new NpgsqlConnectionStringBuilder(rawConnectionString);
        }

        // Disable GSSAPI/Kerberos probing unless explicitly requested, avoiding libgssapi_krb5.so.2 warnings on Linux containers
        if (!rawConnectionString.Contains("Gss Encryption Mode", StringComparison.OrdinalIgnoreCase) &&
            !rawConnectionString.Contains("GssEncryptionMode", StringComparison.OrdinalIgnoreCase))
        {
            builder.GssEncryptionMode = GssEncryptionMode.Disable;
        }

        return builder.ConnectionString;
    }
}
