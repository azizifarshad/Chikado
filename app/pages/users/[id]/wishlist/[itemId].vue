<script lang="ts" setup>
import type { WishlistEntry, WishlistItemDetailResponse } from '~~/shared/types';

const route = useRoute();
const config = useRuntimeConfig();
const { currentUserId } = useUsers();
const { setReserve, setFavorite } = useWishlist();

const id = route.params.id as string;
const itemId = String(route.params.itemId);
const goBack = useGoBack(`/users/${id}/wishlist`);

if (currentUserId.value && id === currentUserId.value) {
  await navigateTo(`/profile/wishlist/${itemId}`, { replace: true });
}

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: res, error } = await useFetch<WishlistItemDetailResponse>(
  `${config.public.apiBase}/api/v1/users/${id}/wishlist/${itemId}`,
  { credentials: 'include', headers }
);

if (error.value || !res.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کادو پیدا نشد',
    fatal: true,
  });
}

const item = ref<WishlistEntry>(structuredClone(res.value.item));

// رزرو (optimistic؛ با خطا برمی‌گردد)
async function onToggleReserve() {
  const it = item.value;
  const prev = { by: it.reservedBy, me: it.reservedByMe };
  const next = !it.reservedByMe;
  it.reservedByMe = next;
  it.reservedBy = next
    ? [{ id: 'me', avatar: '/images/avatar-placeholder.jpg' }]
    : undefined;

  const success = await setReserve(id, it.id, next);
  if (!success) {
    it.reservedBy = prev.by;
    it.reservedByMe = prev.me;
  }
}

async function onToggleFavorite() {
  const it = item.value;
  const next = !it.isFavorite;
  it.isFavorite = next;

  const success = await setFavorite(id, it.id, next);
  if (!success) {
    it.isFavorite = !next;
  }
}
</script>

<template>
  <WishlistItemView
    :is-owner="false"
    :item="item"
    @back="goBack"
    @toggle-reserve="onToggleReserve"
    @toggle-favorite="onToggleFavorite"
  />
</template>
