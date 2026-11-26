<script lang="ts" setup>
import type { WishlistData } from '~~/shared/types';

const route = useRoute();
const config = useRuntimeConfig();
const { currentUserId } = useUsers();

const id = route.params.id as string;
const goBack = useGoBack(`/users/${id}`);

if (currentUserId.value && id === currentUserId.value) {
  await navigateTo('/profile/wishlist', { replace: true });
}

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data, error } = await useFetch<WishlistData>(
  `${config.public.apiBase}/api/v1/users/${id}/wishlist`,
  { credentials: 'include', headers }
);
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
