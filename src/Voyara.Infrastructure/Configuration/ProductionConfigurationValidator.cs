using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Voyara.Infrastructure.Configuration;

/// <summary>Rejects local-only or insecure service settings in non-development hosts.</summary>
public static class ProductionConfigurationValidator
{
    /// <summary>Validates settings that must be explicitly supplied by production deployments.</summary>
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            return;
        }

        var connectionString = configuration["Database:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Database:ConnectionString must be configured outside Development.");
        }

        var database = new SqlConnectionStringBuilder(connectionString);
        if (database.TrustServerCertificate)
        {
            throw new InvalidOperationException(
                "Database:ConnectionString must validate the SQL Server certificate; TrustServerCertificate must be false.");
        }

        if (IsLoopback(database.DataSource))
        {
            throw new InvalidOperationException(
                "Database:ConnectionString must point to the deployed SQL Server, not localhost.");
        }

        if (string.IsNullOrWhiteSpace(configuration["Redis:ConnectionString"]))
        {
            throw new InvalidOperationException("Redis:ConnectionString must be configured outside Development.");
        }

        ValidatePasswordResetEmail(configuration);

        var provider = configuration["Ai:Provider"];
        if (string.Equals(provider, "Stub", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Ai:Provider=Stub is not allowed outside Development.");
        }

        if (!string.Equals(provider, "Ollama", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException("Ai:Provider must be set to Ollama outside Development.");
        }

        var ollamaUrl = configuration["Ai:OllamaBaseUrl"];
        if (!Uri.TryCreate(ollamaUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.IsLoopback)
        {
            throw new InvalidOperationException(
                "Ai:OllamaBaseUrl must be a reachable non-loopback HTTP(S) address outside Development.");
        }
    }

    /// <summary>
    /// Password reset needs working e-mail. A missing e-mail setup does not stop the host (reset requests then answer
    /// with a clear error), but a half-configured or local-only setup would silently send broken links, so reject it.
    /// </summary>
    private static void ValidatePasswordResetEmail(IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration["Email:Host"]))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(configuration["Email:FromAddress"]))
        {
            throw new InvalidOperationException("Email:FromAddress must be configured when Email:Host is set.");
        }

        var frontendUrl = configuration["PasswordReset:FrontendBaseUrl"];
        if (string.IsNullOrWhiteSpace(frontendUrl))
        {
            frontendUrl = configuration["Cors:AllowedOrigins:0"];
        }

        if (!Uri.TryCreate(frontendUrl, UriKind.Absolute, out var frontend)
            || (frontend.Scheme != Uri.UriSchemeHttp && frontend.Scheme != Uri.UriSchemeHttps)
            || frontend.IsLoopback)
        {
            throw new InvalidOperationException(
                "PasswordReset:FrontendBaseUrl must be the public, non-localhost address of the frontend outside Development.");
        }
    }

    private static bool IsLoopback(string dataSource)
    {
        var server = dataSource.Trim();
        if (server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
        {
            server = server[4..];
        }

        server = server.Split(',', '\\')[0].Trim('[', ']');
        return server.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || server.Equals(".", StringComparison.OrdinalIgnoreCase)
            || server.Equals("(local)", StringComparison.OrdinalIgnoreCase)
            || server.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || server.Equals("::1", StringComparison.OrdinalIgnoreCase);
    }
}
