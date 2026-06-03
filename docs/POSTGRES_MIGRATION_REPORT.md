# PostgreSQL Migration Report

Date: 2026-06-01

## Summary

The platform database provider has been migrated from Microsoft SQL Server to PostgreSQL. This was a provider migration only: existing business logic, Wolverine handlers, workflows, Blazor UI, APIs, and manual publishing behavior were preserved.

## Files Changed

- `Directory.Packages.props`
- `src/EngineeringDigest.Infrastructure/EngineeringDigest.Infrastructure.csproj`
- `src/EngineeringDigest.Infrastructure/DependencyInjection/ServiceCollectionExtensions.cs`
- `src/EngineeringDigest.Infrastructure/Messaging/WolverineConfiguration.cs`
- `src/EngineeringDigest.Infrastructure/Persistence/EngineeringDigestDbContext.cs`
- `src/EngineeringDigest.Infrastructure/Persistence/KnowledgeDbContext.cs`
- `src/EngineeringDigest.Infrastructure/Persistence/Configurations/*`
- `src/EngineeringDigest.Infrastructure/Persistence/Migrations/*`
- `src/EngineeringDigest.Infrastructure/Persistence/Migrations/Knowledge/*`
- `src/EngineeringDigest.Infrastructure/Health/PostgresHealthCheck.cs`
- `src/EngineeringDigest.Infrastructure/Knowledge/PostgresKnowledgeStore.cs`
- `src/EngineeringDigest.Admin/appsettings*.json`
- `src/EngineeringDigest.Worker/appsettings*.json`
- `src/EngineeringDigest.Admin/Dockerfile`
- `docker-compose.yml`
- `.env.example`
- `README.md`
- `ARCHITECTURE.md`
- `RUNBOOK.md`
- `PLAN.md`
- `AGENTS.md`
- `SKILLS.md`
- `docs/SEARCH_ARCHITECTURE.md`
- `docs/phase-1-mvp.md`

## Packages Removed

- `Microsoft.EntityFrameworkCore.SqlServer`
- `WolverineFx.SqlServer`

## Packages Added

- `Npgsql.EntityFrameworkCore.PostgreSQL`
- `WolverineFx.Postgresql`

## Migration Notes

- All EF Core registrations now use `UseNpgsql(...)`.
- The application uses `ConnectionStrings:DefaultConnection`.
- Development connection string:
  `Host=localhost;Port=5432;Database=engineering_digest;Username=engineering_digest;Password=change-me`
- Docker connection string:
  `Host=postgres;Port=5432;Database=engineering_digest;Username=engineering_digest;Password=change-me`
- `EngineeringDigestDbContext` and `KnowledgeDbContext` share the same PostgreSQL database and use separate EF migrations history tables.
- PostgreSQL migrations were regenerated from the current model.
- SQL Server-specific column types were replaced with PostgreSQL-compatible types.
- Wolverine message persistence now uses PostgreSQL with the `wolverine` schema and startup resource setup.
- Docker Compose now starts `postgres`, `worker`, `admin-ui`, and `transcript-service`; `pgadmin` is available behind the `tools` profile.
- `docker/postgres/init/` exists for optional first-run PostgreSQL initialization scripts.
- Knowledge embeddings remain text-based vector literals. Native pgvector is intentionally deferred behind the new `IKnowledgeStore` abstraction.

## Known Limitations

- No automated data copy is included from existing SQL Server databases. Existing production data needs a separate export/import plan.
- pgvector is not enabled in this migration. Future work can add the extension, native vector columns, and indexes through a dedicated migration.
- Wolverine creates and updates its PostgreSQL message-storage resources at application startup through JasperFx resource setup, not through EF migrations.
- Docker Compose validation depends on local Docker availability and image download access.

