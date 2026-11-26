<script lang="ts" setup>
import type { WishlistItemDetailResponse } from '~~/shared/types';

const route = useRoute();
const config = useRuntimeConfig();
const auth = useAuth();
const goBack = useGoBack('/profile/wishlist');
const itemId = String(route.params.itemId);
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;

if (!auth.user.value) {
  await auth.fetchMe();
}
const ownerId = auth.user.value?.id;

const { data: res, error } = await useFetch<WishlistItemDetailResponse>(
  () => `${config.public.apiBase}/api/v1/users/${ownerId}/wishlist/${itemId}`,
  { credentials: 'include', headers, immediate: Boolean(ownerId) }
);

if (error.value || !res.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کادو پیدا نشد',
    fatal: true,
  });
}
</script>

<template>
  <WishlistItemView v-if="res" is-owner :item="res.item" @back="goBack" />
</template>
