<script lang="ts" setup>
import type { WishlistData, WishlistVisibility } from '~~/shared/types';

const route = useRoute();
const { currentUserId } = useUsers();

const id = route.params.id as string;
const goBack = useGoBack(`/users/${id}`);
const visibility = computed<WishlistVisibility>(() =>
  route.query.list === 'close_friends' ? 'close_friends' : 'followers'
);

if (currentUserId.value && id === currentUserId.value) {
  await navigateTo(`/profile/wishlist?list=${visibility.value}`, { replace: true });
}

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data, error } = await useFetch<WishlistData>(
  `/api/v1/users/${id}/wishlist`,
  {
    query: computed(() => ({ visibility: visibility.value })),
    credentials: 'include',
    headers,
    watch: [visibility],
  }
);
if (error.value || !data.value) {
  const status = (error.value as { statusCode?: number } | null)?.statusCode;
  throw createError({
    statusCode: status === 403 ? 403 : 404,
    statusMessage:
      status === 403
        ? 'شما به این ویش‌لیست دسترسی ندارید'
        : 'لیست پیدا نشد',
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
    :visibility="data.visibility"
    :items="data.items"
    @back="goBack"
  />
</template>
