<script lang="ts" setup>
import type { ProfileUser } from '~~/shared/types';

const route = useRoute();
const { currentUserId, setFollow, acceptFollowRequest, rejectFollowRequest } = useUsers();
const { fetchNotifications } = useNotifications();
const notify = useNotify();
const goBack = useGoBack('/contacts');

const id = route.params.id as string;
const isSelf = computed(() => !!currentUserId.value && id === currentUserId.value);

// آیدی خودم → صفحه پروفایل خودم
if (isSelf.value) {
  await navigateTo('/', { replace: true });
}

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: user, error: userError } = await useFetch<ProfileUser>(
  `/api/v1/users/${id}`,
  { credentials: 'include', headers }
);
if (!isSelf.value && (userError.value || !user.value)) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کاربر پیدا نشد',
    fatal: true,
  });
}

const followBusy = ref(false);

// فقط ۴ کادوی اول برای پیش‌نمایش
const preview = computed(() =>
  (user.value?.wishlist ?? []).slice(0, 4)
);

async function onToggleFollow() {
  const u = user.value;
  if (!u || followBusy.value) return;

  const prevStatus = u.followStatus ?? (u.isFollowing ? 'accepted' : 'none');
  const prevIsFollowing = !!u.isFollowing;
  const prevFollowers = u.followers;
  const prevMutual = !!u.isMutualFollow;
  const nextFollow = prevStatus === 'none';

  followBusy.value = true;
  u.followStatus = nextFollow ? 'pending' : 'none';
  u.isFollowing = false;
  u.isMutualFollow = false;
  if (!nextFollow && prevIsFollowing) {
    u.followers = Math.max(0, u.followers - 1);
  }

  try {
    const res = await setFollow(u.id, nextFollow);
    if (res) {
      u.followStatus = res.followStatus;
      u.incomingFollowStatus = res.incomingFollowStatus;
      u.isFollowing = res.isFollowing;
      u.isMutualFollow = res.isMutualFollow;
      u.followers = res.followers;
      if (!res.isFollowing && prevIsFollowing) {
        await refreshNuxtData();
      }
      notify.success(
        nextFollow
          ? 'درخواست دنبال کردن ارسال شد'
          : prevIsFollowing
            ? 'لغو دنبال کردن انجام شد'
            : 'درخواست لغو شد'
      );
    }
  } catch {
    u.followStatus = prevStatus;
    u.isFollowing = prevIsFollowing;
    u.followers = prevFollowers;
    u.isMutualFollow = prevMutual;
    notify.error('به‌روزرسانی وضعیت دنبال کردن انجام نشد');
  } finally {
    followBusy.value = false;
  }
}

async function onRespondIncoming(accept: boolean) {
  const u = user.value;
  if (!u || followBusy.value) return;

  const prevIncoming = u.incomingFollowStatus ?? 'none';
  const prevFollowing = u.following;
  const prevMutual = !!u.isMutualFollow;

  followBusy.value = true;
  u.incomingFollowStatus = accept ? 'accepted' : 'none';
  if (accept) {
    u.following += 1;
    if (u.followStatus === 'accepted') {
      u.isMutualFollow = true;
    }
  }

  try {
    const res = accept
      ? await acceptFollowRequest(u.id)
      : await rejectFollowRequest(u.id);
    u.isMutualFollow = res.isMutualFollow;
    void fetchNotifications(true);
    notify.success(accept ? `درخواست ${u.name} تایید شد` : 'درخواست رد شد');
  } catch {
    u.incomingFollowStatus = prevIncoming;
    u.following = prevFollowing;
    u.isMutualFollow = prevMutual;
    notify.error('ثبت پاسخ با خطا مواجه شد');
  } finally {
    followBusy.value = false;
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
    :wishlists="user.wishlists"
    :follow-busy="followBusy"
    @toggle-follow="onToggleFollow"
    @respond-incoming="onRespondIncoming"
    @back="goBack"
  />
</template>
