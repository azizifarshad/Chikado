# Tasks

## 1. Abstract File Storage (Local Disk)

- [x] 1.1 Define `IFileStorageService` in `Chikado.Application` and implement `LocalDiskFileStorageService` in `Chikado.Infrastructure` with 10MB limit, image magic-byte validation (JPEG/PNG/WebP/GIF), and `/uploads` static file serving in `Program.cs`.
- [x] 1.2 Add unit tests in `Chikado.UnitTests` verifying file size limit, allowed image extensions/magic bytes, and rejection of invalid files.

## 2. User Profile, Search & Mutual Follow Backend

- [x] 2.1 Implement `IUserProfileService` and `UserProfileService` supporting `GetMyProfile`, `UpdateMyProfile`, `UpdateAvatar`, `UpdateCover`, `GetUserById`, `SearchUsers`, and `SetFollow` (returning `isFollowing`, `isMutualFollow`, `followers`).
- [x] 2.2 Implement `/api/v1/profile/*` and `/api/v1/users/*` Minimal API endpoints with `[Authorize]` protection and add integration tests in `Chikado.IntegrationTests` verifying profile edit, avatar upload, self-follow rejection (`400`), and mutual-follow detection.

## 3. Nuxt 4 Profile & Users Integration

- [x] 3.1 Create `app/pages/profile/edit.vue` and update `app/composables/useUsers.ts`, `app/pages/index.vue`, and `app/pages/users/[id]/index.vue` to call `/api/v1/profile` and `/api/v1/users/*` with `credentials: 'include'`.
- [x] 3.2 Run `dotnet test backend/Chikado.sln` and `docker compose up -d --build --wait` to verify all tests and live containers pass.
