# Tasks

## 1. OpenSpec
- [x] 1.1 Create proposal, user-profiles spec delta, design, and tasks artifacts

## 2. Backend
- [x] 2.1 Add `HasLockedWishlist` to `UserProfileDto` and populate securely in `UserProfileService` (`BuildProfileDtoAsync` & `SearchUsersAsync`)
- [x] 2.2 Add integration tests verifying `hasLockedWishlist` behavior, zero data leak, and close-friends secrecy

## 3. Frontend
- [x] 3.1 Add `hasLockedWishlist?: boolean` to `shared/types/user.ts`
- [x] 3.2 Update `app/components/profile/ProfileView.vue` to render opaque blurred placeholder cards + lock overlay when `hasLockedWishlist` is true and keep existing empty-lock card otherwise

## 4. Verification
- [x] 4.1 Validate OpenSpec change strictly, run `dotnet test backend/Chikado.sln`, run `npm run build`, and update local Docker containers
