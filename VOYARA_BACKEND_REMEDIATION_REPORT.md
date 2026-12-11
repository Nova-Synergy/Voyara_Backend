# Voyara Backend Remediation Report

Date: 2026-12-11

## Files changed

- `.github/workflows/ci.yml`
- `src/Voyara.Api/appsettings.Development.json`
- `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`
- `tests/Voyara.Application.UnitTests/CultureRules/CultureRulesTests.cs`
- `tests/Voyara.Application.UnitTests/SafetyEmergency/SafetyEmergencyTests.cs`
- `VOYARA_BACKEND_REMEDIATION_REPORT.md` (this report)

The repository already contained user changes in `src/Voyara.Application/DTOs/Users/AdminUserDtos.cs`, `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`, and `src/Voyara.Infrastructure/Persistence/VoyaraDbContext.cs`. They were preserved. The DTO constructor parameter XML documentation was already present and complete; no DTO edits were made during remediation. The workflow, Development settings, DTO, and DbContext changes from the earlier remediation remain present.

## Exact changes made

- Replaced `Jwt:SigningKey` in tracked Development settings with an empty string. The app accepts configuration from .NET providers, including `Jwt__SigningKey`. No production secret was added.
- Updated both CI jobs that use SQL Server to generate a 32-character password using Python's `secrets` module for each job run. Each generated password is passed to both its SQL Server container and the integration-test connection string. Both steps issue `add-mask` before subsequent password use, and `%` is excluded from both character pools to avoid workflow-command percent decoding. The existing health-check parameters and 90 two-second polling attempts (about 180 seconds) are retained. Masking correction is verified by source inspection; hosted verification and a fresh GitHub Actions run remain pending.
- Added scoped Infrastructure registrations for `IDestinationMapReader`, `IRuleScopeLookup`, and `ILocalRuleReader`, using the existing EF Core implementations. The Architecture Tests validate the service provider and MediatR handlers.
- Corrected CultureRules and SafetyEmergency test fixtures to use valid, stable city GUIDs. Fake destination lookups now return the same city GUID used by the fixtures. Production validation and test assertions were not weakened.
- No Dockerfile or Docker build-command changes were made because no reproducible Docker defect was identified.

## Status

- **PASS — Development key removed:** tracked Development configuration contains an empty key; a scan found no previous development or CI password literals in tracked source/workflow configuration.
- **PASS — JWT validation preserved:** startup rejects keys under 32 UTF-8 bytes; signature, lifetime, HS256, and configured issuer/audience validation remain enabled. Production configuration validation was not changed.
- **PASS — API startup without a signing key:** running the Development API with `Jwt__SigningKey` empty exited before serving requests with the expected minimum-key `InvalidOperationException`.
- **PASS — CI credential implementation by source inspection:** both jobs generate independent cryptographically random credentials and use each same generated value for its SQL Server container and test connection string. Health checks remain configured. A fresh GitHub Actions run is **NOT VERIFIED**.
- **PASS — CI masking correction by source inspection:** both character pools exclude `%`; each `add-mask` command remains before password use. Hosted masking behavior is **NOT VERIFIED**.
- **PASS — Infrastructure DI registrations:** `IDestinationMapReader`, `IRuleScopeLookup`, and `ILocalRuleReader` are registered with scoped lifetimes using existing implementations.
- **PASS — DTO XML parameter coverage by inspection:** both public record constructors have matching `<param>` documentation; these changes were present in the user's working tree.
- **NOT VERIFIED — Workflow YAML validation:** no dedicated workflow validator was run.
- **BLOCKED — Docker verification:** Docker Engine was unavailable, so no container image builds or runtime checks were performed.
- **BLOCKED — Hosted Docker failure investigation:** complete GitHub Actions logs could not be retrieved; no Docker root cause is claimed.
- **PASS — Dockerfile/build-context inspection:** both Dockerfiles' COPY paths, project references, restore/publish targets, .NET 10 SDK/runtime image tags, and path casing were inspected. This is not a Linux container build.
- **PASS — Application Unit Tests:** 172/172 passed when run outside the restricted sandbox with `--no-build --no-restore --configuration Release`.
- **PASS — Architecture Tests:** 11/11 passed when run outside the restricted sandbox with `--no-build --no-restore --configuration Release`, including `ServiceProvider_ValidatesOnBuild_AndResolvesAllMediatRHandlers`.
- **PASS — Release build (SDK qualification):** `dotnet build Voyara.sln --no-restore --configuration Release --disable-build-servers -m:1` succeeded with 0 warnings and 0 errors using SDK `11.0.100-rc.3.26522.148` to build `net10.0` targets. This does not establish .NET 10 SDK compatibility.
- **PASS — Sandbox failure diagnosis:** testhost attempts inside the restricted sandbox failed with `SocketException (10013)`, “An attempt was made to access a socket in a way forbidden by its access permissions,” during VSTest communication setup before test cases ran. The same minimal test and both full test projects succeeded outside the sandbox.
- **NOT VERIFIED — .NET 10 SDK CI compatibility:** no .NET 10 SDK is installed locally (available SDKs: 9.0.321 and 11.0.100-rc.3.26522.148). The passing tests used the .NET 11 Preview SDK and .NET 10 runtime 10.0.14. A fresh GitHub Actions run remains necessary to verify the CI SDK/toolchain.
- **PASS — `git diff --check`:** completed without errors.

## Security impact

The reusable JWT signing key and reusable CI SQL Server password were removed from tracked configuration. Development and CI credentials are supplied or generated at runtime. JWT validation requirements were not relaxed. Both CI mask commands precede password use, and `%` is excluded from their password pools; this correction is verified by source inspection, not by a hosted log.

## Verification commands

The following project test commands were run sequentially outside the restricted sandbox against the previously built Release assemblies. They used the .NET 11 Preview SDK CLI; testhost ran on .NET 10.0.14:

```powershell
dotnet test tests/Voyara.Application.UnitTests/Voyara.Application.UnitTests.csproj --no-build --no-restore --configuration Release --diag:C:\Users\nabil\.codex\visualizations\2026\12\11\01a26392-d7f3-7643-b133-111bdf41805d\voyara-vstest-diagnostics-20261211\application-unit-tests-elevated.vstest.log --logger 'console;verbosity=detailed'
dotnet test tests/Voyara.ArchitectureTests/Voyara.ArchitectureTests.csproj --no-build --no-restore --configuration Release --diag:C:\Users\nabil\.codex\visualizations\2026\12\11\01a26392-d7f3-7643-b133-111bdf41805d\voyara-vstest-diagnostics-20261211\architecture-tests-elevated.vstest.log --logger 'console;verbosity=detailed'
```

Results: Application Unit Tests **172/172 PASS**; Architecture Tests **11/11 PASS**. Diagnostic logs were saved under `C:\Users\nabil\.codex\visualizations\2026\12\11\01a26392-d7f3-7643-b133-111bdf41805d\voyara-vstest-diagnostics-20261211`.

For CI-equivalent verification, run with the .NET 10 SDK and inspect a fresh GitHub Actions run. Also validate `.github/workflows/ci.yml` with `actionlint` or the repository's standard workflow validator, and run Docker builds where Docker Engine is available.

## Git diff summary

- `.github/workflows/ci.yml`: replaces hard-coded SQL passwords with per-job random credentials, excludes `%` from both general and required-special pools, and retains the matching SQL Server startup health waits with 90 two-second polling attempts (about 180 seconds).
- `src/Voyara.Api/appsettings.Development.json`: sets `Jwt:SigningKey` to an empty value.
- `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`: adds the three scoped registrations; pre-existing import cleanup is retained.
- `tests/Voyara.Application.UnitTests/CultureRules/CultureRulesTests.cs` and `tests/Voyara.Application.UnitTests/SafetyEmergency/SafetyEmergencyTests.cs`: use valid stable city GUIDs in fixtures and match fake destination city IDs to those fixtures.
- `src/Voyara.Application/DTOs/Users/AdminUserDtos.cs` and `src/Voyara.Infrastructure/Persistence/VoyaraDbContext.cs`: existing user edits remain present and were not changed as part of this test remediation.
- `VOYARA_BACKEND_REMEDIATION_REPORT.md` is untracked until deliberately added.
- No commits or pushes were made.
