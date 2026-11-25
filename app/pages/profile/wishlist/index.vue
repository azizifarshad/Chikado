<script lang="ts" setup>
import type { WishlistData } from '~~/shared/types';

const goBack = useGoBack('/profile');

const { data, error } = await useFetch<WishlistData>('/api/users/me/wishlist');
if (error.value || !data.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'لیست پیدا نشد',
    fatal: true,
  });
}
</script>

<template>
  <WishlistListView
    v-if="data"
    is-owner
    :owner="data.owner"
    :title="data.title"
    :items="data.items"
    @back="goBack"
  />
</template>
