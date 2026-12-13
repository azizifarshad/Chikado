# Tasks

## 1. Backend Privacy Enforcement & Tests

- [x] 1.1 Update `UserProfileService.BuildWishlistPreviewItems` and `WishlistService.MapItem` so `isReserved` is always `false` when `isOwner` is `true` while keeping `isReserved` intact for non-owner authorized viewers; verify by inspecting both methods
- [x] 1.2 Update `WishlistIntegrationTests` to assert `isReserved == false`, `reservedByMe == false`, and `reservedBy == null` for owner requests (`/api/v1/profile`, `/api/v1/users/{ownerId}`, `/api/v1/users/{ownerId}/wishlist`, `/api/v1/users/{ownerId}/wishlist/{itemId}`) while preserving visitor assertions; verify `dotnet test` passes

## 2. Frontend UI Guard & Typecheck

- [x] 2.1 Hide reservation badges for owners (`!isOwner`) in `ProfileView.vue`, `WishlistListView.vue`, and `WishlistItemView.vue` (and remove the owner-only reserved pill in `WishlistItemView.vue`); verify with `npm run typecheck`
