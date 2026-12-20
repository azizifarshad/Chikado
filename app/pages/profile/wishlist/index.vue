<script lang="ts" setup>
import type { WishlistData, WishlistVisibility } from '~~/shared/types';

const route = useRoute();
const auth = useAuth();
const goBack = useGoBack('/');

if (!auth.user.value) {
  await auth.fetchMe();
}
const ownerId = auth.user.value?.id;
const visibility = computed<WishlistVisibility>(() =>
  route.query.list === 'close_friends' ? 'close_friends' : 'followers'
);

const { data, error, refresh } = await useApiFetch<WishlistData>(
  () => `/api/v1/users/${ownerId}/wishlist`,
  {
    query: computed(() => ({ visibility: visibility.value })),
    immediate: Boolean(ownerId),
    watch: [visibility],
    deep: true,
  }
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
    :visibility="data.visibility"
    :is-public="data.isPublic"
    :items="data.items"
    @title-updated="(t) => { if (data) data = { ...data, title: t }; }"
    @privacy-updated="(p) => { if (data) data = { ...data, isPublic: p }; }"
    @changed="() => refresh()"
    @back="goBack"
  />
</template>
