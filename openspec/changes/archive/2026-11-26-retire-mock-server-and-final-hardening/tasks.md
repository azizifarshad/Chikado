# Tasks

## 1. Backend Startup Bootstrap

- [x] 1.1 Add startup `MigrateAsync()` and `SystemCalendarSeeder.SeedAsync()` execution in `backend/src/Chikado.Api/Program.cs` (guarded by `!app.Environment.IsEnvironment("Testing")`) and verify `dotnet test backend/Chikado.sln` passes.

## 2. Retire Mock Nitro Server & Final Verification

- [x] 2.1 Inline static data in `server/api/about/index.get.ts` and remove `server/utils/storage.ts`, `server/data/`, and all mock `server/api/{auth,calendar,contacts,notifications,profile,users}` files.
- [x] 2.2 Run `dotnet test backend/Chikado.sln` and `docker compose up -d --build --wait`, and verify `/health`, `http://localhost:3000`, and `http://localhost:3000/about` return `200 OK`.
