# Tasks

## 1. Wishlist & Reservation Backend

- [x] 1.1 Define `IWishlistService` and DTOs in `Chikado.Application/Wishlists/` and implement `WishlistService` in `Chikado.Infrastructure/Wishlists/` with ownership checks (`403`), `http/https` link validation, single-reserver enforcement (`409`), and server-side reserver privacy filtering.
- [x] 1.2 Implement `/api/v1/users/{id:guid}/wishlist*`, `/api/v1/wishlist/items/{itemId:guid}`, `/api/v1/wishlist/upload-image`, and `/api/v1/profile/reserved` endpoints in `Chikado.Api/Endpoints/WishlistEndpoints.cs`.

## 2. Integration Tests (Privacy & Concurrency)

- [x] 2.1 Add integration tests in `Chikado.IntegrationTests/WishlistIntegrationTests.cs` verifying: item CRUD, ownership `403`, image upload, owner self-reserve `400`, second-user reserve `409`, reserver privacy (`reservedBy` hidden from owner), favorite toggle, and `/api/v1/profile/reserved`, and verify `dotnet test backend/Chikado.sln` passes.

## 3. Nuxt 4 Wishlist Integration

- [x] 3.1 Update `app/composables/useWishlist.ts`, `app/components/AddWishlistItemModal.vue` (real image upload replacing `blob:` URL), and pages under `app/pages/profile/wishlist/`, `app/pages/profile/reserved.vue`, and `app/pages/users/[id]/wishlist/` to use the `.NET 10` API.
- [x] 3.2 Run `dotnet test backend/Chikado.sln` and verify `npm run build` succeeds cleanly.
