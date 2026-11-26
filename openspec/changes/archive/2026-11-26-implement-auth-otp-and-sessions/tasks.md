# Tasks

## 1. Infrastructure: Redis OTP, Rate Limiting & Melipayamak SMS

- [x] 1.1 Add `StackExchange.Redis` and `Microsoft.AspNetCore.Authentication.JwtBearer` packages to `Chikado.Infrastructure` / `Chikado.Api`, configure Redis connection, and implement `IOtpService` (`RedisOtpService`) with 2-minute TTL, max 5 failed attempts, and 60-second resend cooldown (`429`).
- [x] 1.2 Implement `ISmsSender` with `MelipayamakSmsSender` (configurable via `Sms:*`) and `MockSmsSender` for Development/Testing, and add unit tests verifying OTP generation, expiration, cooldown, and attempt lockout.

## 2. Auth Service, JWT & HttpOnly Cookie Session

- [x] 2.1 Implement `IJwtTokenService` and `IAuthService` in `Chikado.Application` / `Chikado.Infrastructure` supporting: `Register` (`username`, `phoneNumber`, `password`, `birthDate` + OTP), `VerifyPhoneOtp`, `LoginWithPassword` (`username` or `phoneNumber` + `password`), `SendLoginOtp`, `LoginWithOtp`, `RefreshSession` (with token rotation), `Logout`, and `ForgetPassword`/`ResetPassword` via OTP.
- [x] 2.2 Configure JWT Bearer authentication in `Chikado.Api/Program.cs` reading `chikado_access_token` from `HttpOnly` cookie, configure CORS with credentials for the Nuxt origin, and expose `/api/v1/auth/*` endpoints including `GET /api/v1/auth/me` (`[Authorize]`).

## 3. Integration Tests (Auth Flows)

- [x] 3.1 Add integration tests in `Chikado.IntegrationTests` covering registration + OTP verification, duplicate username/phone (`409`), password login, OTP login, invalid credentials (`401`), OTP cooldown (`429`), refresh token rotation, and logout revocation, and verify `dotnet test backend/Chikado.sln` passes.

## 4. Nuxt 4 Frontend Integration

- [x] 4.1 Configure `runtimeConfig.public.apiBase` in `nuxt.config.ts`, create `app/composables/useAuth.ts`, and update `app/pages/register.vue` (adding `phoneNumber`, `birthDate`, and OTP verification step), `app/pages/login.vue` (supporting password mode and OTP mode), and `app/pages/forget.vue` to call `/api/v1/auth/*` with `credentials: 'include'`.
- [x] 4.2 Verify `npm run build` and `docker compose up -d --build` succeed cleanly with the updated auth pages.
