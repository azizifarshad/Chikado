<script lang="ts" setup>
import type { WishlistData } from '~~/shared/types';

const config = useRuntimeConfig();
const auth = useAuth();
const goBack = useGoBack('/profile');
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;

if (!auth.user.value) {
  await auth.fetchMe();
}
const ownerId = auth.user.value?.id;

const { data, error } = await useFetch<WishlistData>(
  () => `${config.public.apiBase}/api/v1/users/${ownerId}/wishlist`,
  { credentials: 'include', headers, immediate: Boolean(ownerId) }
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
    is-owner
    :owner="data.owner"
    :title="data.title"
    :items="data.items"
    @back="goBack"
  />
</template>
