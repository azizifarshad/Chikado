<script lang="ts" setup>
import type { WishlistData, WishlistVisibility } from '~~/shared/types';
import { buildAuthRoute } from '~/utils/authRedirect';

const route = useRoute();
const auth = useAuth();
const { currentUserId } = useUsers();

const id = route.params.id as string;
const goBack = useGoBack(`/users/${id}`);
const visibility = computed<WishlistVisibility>(() =>
  route.query.list === 'close_friends' ? 'close_friends' : 'followers'
);

if (currentUserId.value && id === currentUserId.value) {
  await navigateTo(`/profile/wishlist?list=${visibility.value}`, { replace: true });
}

const { data, error } = await useApiFetch<WishlistData>(
  `/api/v1/users/${id}/wishlist`,
  {
    query: computed(() => ({ visibility: visibility.value })),
    watch: [visibility],
  }
);
if (error.value || !data.value) {
  const status = (error.value as { statusCode?: number } | null)?.statusCode;
  if (!auth.isAuthenticated.value && status === 401) {
    await navigateTo(buildAuthRoute('/login', route.fullPath), { replace: true });
  } else {
    throw createError({
      statusCode: status === 403 ? 403 : 404,
      statusMessage:
        status === 403
          ? 'شما به این لیست کادو دسترسی ندارید'
          : 'لیست پیدا نشد',
      fatal: true,
    });
  }
}
</script>

<template>
  <WishlistListView
    v-if="data"
    :is-owner="false"
    :owner="data.owner"
    :title="data.title"
    :visibility="data.visibility"
    :is-public="data.isPublic"
    :items="data.items"
    @back="goBack"
  />
</template>
