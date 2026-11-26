<script lang="ts" setup>
import type { ProfileUser, WishlistData } from '~~/shared/types';

const route = useRoute();
const config = useRuntimeConfig();
const { currentUserId, setFollow } = useUsers();
const goBack = useGoBack('/contacts');

const id = route.params.id as string;
const isSelf = computed(() => !!currentUserId.value && id === currentUserId.value);

// آیدی خودم → صفحه پروفایل خودم
if (isSelf.value) {
  await navigateTo('/', { replace: true });
}

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: user, error: userError } = await useFetch<ProfileUser>(
  `${config.public.apiBase}/api/v1/users/${id}`,
  { credentials: 'include', headers }
);
if (!isSelf.value && (userError.value || !user.value)) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کاربر پیدا نشد',
    fatal: true,
  });
}

const { data: wishlistData } = await useFetch<WishlistData>(`/api/users/${id}/wishlist`);

// فقط ۴ کادوی اول برای پیش‌نمایش
const preview = computed(() =>
  (wishlistData.value?.items ?? [])
    .slice(0, 4)
    .map((i) => ({ id: i.id, image: i.image, alt: i.title }))
);

async function onToggleFollow() {
  const u = user.value;
  if (!u) return;
  const next = !u.isFollowing;
  u.isFollowing = next;
  u.followers += next ? 1 : -1;
  try {
    const res = await setFollow(u.id, next);
    if (res) {
      u.isFollowing = res.isFollowing;
      u.followers = res.followers;
    }
  } catch {
    u.isFollowing = !next;
    u.followers += next ? -1 : 1;
  }
}
</script>

<template>
  <ProfileView
    v-if="user"
    :is-owner="false"
    :user="user"
    :wishlist="preview"
    :wishlist-count="user.wishlistCount"
    @toggle-follow="onToggleFollow"
    @back="goBack"
  />
</template>
