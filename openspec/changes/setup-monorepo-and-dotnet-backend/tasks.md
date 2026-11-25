# Tasks

## 1. Environment & Monorepo Scaffolding

- [x] 1.1 Create `.env.example` at the repository root with documented variables for `POSTGRES_*`, `REDIS_*`, `BACKEND_*`, and `NUXT_*`, and verify `.gitignore` keeps `.env` ignored while tracking `.env.example`.
- [ ] 1.2 Create the `.NET 10` solution `backend/Chikado.sln` with projects `Chikado.Domain`, `Chikado.Application`, `Chikado.Infrastructure`, `Chikado.Api`, `Chikado.UnitTests`, and `Chikado.IntegrationTests`, and verify `dotnet build backend/Chikado.sln` succeeds.

## 2. Backend Core Infrastructure (Logging, Errors, Health)

- [ ] 2.1 Configure Serilog structured logging and global `ProblemDetails` exception handling in `Chikado.Api`, and verify unhandled exceptions return RFC 9457 JSON without stack traces in production mode.
- [ ] 2.2 Implement `/health` endpoint with PostgreSQL and Redis health checks (`AspNetCore.HealthChecks.NpgSql`, `AspNetCore.HealthChecks.Redis`) and add an integration test verifying `200 OK` when dependencies are healthy and `503` when unreachable.

## 3. Containerization & Docker Compose

- [ ] 3.1 Create multi-stage `backend/Dockerfile` (.NET 10 SDK/ASP.NET) and `Dockerfile` for the Nuxt 4 frontend, and verify both images build cleanly.
- [ ] 3.2 Create `docker-compose.yml` defining `postgres`, `redis`, `backend`, and `frontend` services with persistent volumes (`postgres_data`, `uploads_data`) and healthchecks, and verify `docker compose config` passes and `GET /health` returns `200 OK`.

## 4. Verification

- [ ] 4.1 Run `dotnet test backend/Chikado.sln` and verify all unit and integration tests pass.
