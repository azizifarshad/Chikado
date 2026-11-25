<script lang="ts" setup>
import type { WishlistItemDetailResponse } from '~~/shared/types';

const route = useRoute();
const goBack = useGoBack('/profile/wishlist');
const itemId = Number(route.params.itemId);

const { data: res, error } = await useFetch<WishlistItemDetailResponse>(
  `/api/users/me/wishlist/${itemId}`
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
