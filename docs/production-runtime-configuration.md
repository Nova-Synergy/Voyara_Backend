# Production runtime configuration

The API and Worker intentionally have no production localhost fallbacks. Set these values in the deployment secret/configuration store:

| Environment variable | Purpose |
| --- | --- |
| `Database__ConnectionString` | SQL Server connection using a trusted TLS certificate. `TrustServerCertificate=True` is rejected outside Development. |
| `Redis__ConnectionString` | Shared Redis endpoint used for caching and distributed API rate limits. |
| `Ai__OllamaBaseUrl` | Reachable Ollama service address; container deployments must use the service DNS name, not `localhost`. |
| `Ai__Provider` | Set to `Ollama`; the `Stub` provider is rejected outside Development. |
| `Ai__Model` | Installed Ollama model identifier. |
| `Jwt__SigningKey` | Secret signing key; use the deployment secret store. |
| `Cors__AllowedOrigins__0` | First browser client origin. Add more entries as `__1`, `__2`, and so on. |
| `ReverseProxy__KnownProxies__0` | Trusted proxy IP that supplies `X-Forwarded-For` and `X-Forwarded-Proto`; add additional trusted proxies as needed. |

Forwarded headers are accepted only from configured proxies (plus ASP.NET Core's loopback defaults). The API applies forwarded scheme and client IP before HTTPS redirection and IP-partitioned authentication limits.

Authentication and AI request quotas use Redis fixed windows, so all API replicas share the same limits. If Redis is unavailable, protected-by-rate-limit endpoints return `503` rather than silently disabling the quotas. Configure Redis availability and alert on its health check before scaling the API.

Development-only local connection strings and the self-signed SQL certificate override live in `appsettings.Development.json`.
