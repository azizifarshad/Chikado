<script lang="ts" setup>
import type { WishlistData } from '~~/shared/types';

const route = useRoute();
const { currentUserId } = useUsers();

const id = route.params.id as string;
const goBack = useGoBack(`/users/${id}`);

if (id === currentUserId) {
  await navigateTo('/profile/wishlist', { replace: true });
}

const { data, error } = await useFetch<WishlistData>(`/api/users/${id}/wishlist`);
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
    :is-owner="false"
    :owner="data.owner"
    :title="data.title"
    :items="data.items"
    @back="goBack"
  />
</template>
