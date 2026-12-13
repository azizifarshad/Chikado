# Tasks

## 1. Shared Phone & Identifier Normalization Utilities

- [x] 1.1 Implement `sanitizeIranPhoneInput`, `applySanitizedInput`, and `applySanitizedPaste` in `app/utils/username.ts`, and update `sanitizeLoginIdentifierInput` and `analyzeLoginIdentifier` so phone candidates auto-prepend `0` on `9...` and normalize `+98`/`0098`/`989` while keeping username mode (`[a-zA-Z_]`), `inputmode="text"`, and existing validations unchanged; verify with `npm run typecheck`.

## 2. Web & Admin Phone Input Integration

- [x] 2.1 Update password `identifier` and OTP `phoneNumber` inputs in `app/pages/login.vue` and admin `identifier` input in `app/admin/pages/login.vue` to use the shared input/paste sanitizers while preserving existing labels, `inputmode="text"`, `maxlength`, and error rules; verify behavior via code inspection and `npm run typecheck`.
- [x] 2.2 Update `app/pages/register.vue` (`phoneNumber` and `route.query.phone`), `app/pages/forget.vue` (`phoneNumber`), and `app/components/admin/AdminEditUserModal.vue` (`phoneNumber`) to use `sanitizeIranPhoneInput`, `applySanitizedInput`, and `applySanitizedPaste` while keeping all existing form rules intact; verify with `npm run typecheck`.

## 3. Verification

- [x] 3.1 Run `openspec validate auto-prepend-zero-iran-phone`, `openspec validate --specs`, `npm run typecheck`, `npm run build`, and `dotnet test backend/tests/Chikado.UnitTests/Chikado.UnitTests.csproj` and verify all checks pass cleanly.

## Workflow follow-up

- Review local changes with the user and archive `auto-prepend-zero-iran-phone` before/with commit if approved.
