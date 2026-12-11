# Voyara container deployment notes

The API and background Worker are built as separate .NET 10 containers. The images use non-root users. Persist `/app/file-storage` if profile images or other local files must survive container replacement.

## Required configuration

Set environment-specific values through the deployment secret/configuration manager:

- `Jwt__SigningKey`: at least 32 UTF-8 bytes; never place it in an image or committed settings file.
- `Database__ConnectionString`: a SQL Server connection reachable from each container. The local Windows integrated-auth default is not suitable for Linux containers.
- `Redis__ConnectionString`: a Redis endpoint reachable from each container.
- `Cors__AllowedOrigins__0` (and additional indexed entries): the exact browser origins allowed to call the API.
- `Ai__OllamaBaseUrl`: the Ollama endpoint reachable from the API container; `localhost` refers to the container itself.

Set `ASPNETCORE_ENVIRONMENT=Production` for the API. The API listens on port 8080 in the container. Expose it only through the chosen ingress/load balancer, which should terminate external TLS.

## Worker and database operations

Run one Worker replica until the outbox processor has an atomic multi-worker claim/lock and an integration test covering concurrent processors. Applying EF migrations is a deployment step and is not performed automatically by either container; run the reviewed migration command before rollout.

The `/health` endpoint checks SQL Server and Redis. Redis reports degraded when unavailable because cache operations fail open; SQL Server is required for healthy status.
