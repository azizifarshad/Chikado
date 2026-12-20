<script lang="ts" setup>
import type { ProfileUser } from '~~/shared/types';
import { buildAuthRoute } from '~/utils/authRedirect';

const route = useRoute();
const auth = useAuth();
const { currentUserId, setFollow, acceptFollowRequest, rejectFollowRequest } = useUsers();
const { fetchNotifications } = useNotifications();
const notify = useNotify();
const goBack = useGoBack(auth.isAuthenticated.value ? '/contacts' : '/login');

const id = route.params.id as string;
const isSelf = computed(() => !!currentUserId.value && id === currentUserId.value);

// آیدی خودم → صفحه پروفایل خودم
if (isSelf.value) {
  await navigateTo('/', { replace: true });
}

const { data: user, error: userError, refresh } = await useApiFetch<ProfileUser>(
  `/api/v1/users/${id}`,
  { deep: true }
);
const hasPublicWishlist = computed(() =>
  Boolean(user.value?.wishlists?.some((w) => w.isPublic))
);

if (!isSelf.value && (userError.value || !user.value)) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کاربر پیدا نشد',
    fatal: true,
  });
}

if (!auth.isAuthenticated.value && !hasPublicWishlist.value) {
  await navigateTo(buildAuthRoute('/login', route.fullPath), { replace: true });
}

const { lastFollowEvent, followEventSeq } = useRealtime();
const contactsStore = useContacts();

watch(followEventSeq, () => {
  if (lastFollowEvent.value?.actorUserId === id) {
    void refresh();
  }
});

const followBusy = ref(false);

// فقط ۴ کادوی اول برای پیش‌نمایش
const preview = computed(() =>
  (user.value?.wishlist ?? []).slice(0, 4)
);

async function onToggleFollow() {
  if (!auth.isAuthenticated.value) {
    await navigateTo(buildAuthRoute('/login', route.fullPath));
    return;
  }

  const u = user.value;
  if (!u || followBusy.value) return;

  const prevStatus = u.followStatus ?? (u.isFollowing ? 'accepted' : 'none');
  const prevIsFollowing = !!u.isFollowing;
  const prevFollowers = u.followers;
  const prevMutual = !!u.isMutualFollow;
  const nextFollow = prevStatus === 'none';

  followBusy.value = true;
  user.value = {
    ...u,
    followStatus: nextFollow ? 'pending' : 'none',
    isFollowing: false,
    isMutualFollow: false,
    followers: !nextFollow && prevIsFollowing ? Math.max(0, u.followers - 1) : u.followers,
  };

  try {
    const res = await setFollow(u.id, nextFollow);
    if (res && user.value) {
      user.value = {
        ...user.value,
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
        followers: res.followers,
      };
      if (!res.isFollowing && prevIsFollowing) {
        await refresh();
      }
      contactsStore.applyFollowUpdate(u.id, {
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
      });
      notify.success(
        nextFollow
          ? 'درخواست دنبال کردن ارسال شد'
          : prevIsFollowing
            ? 'لغو دنبال کردن انجام شد'
            : 'درخواست لغو شد'
      );
    }
  } catch {
    user.value = {
      ...u,
      followStatus: prevStatus,
      isFollowing: prevIsFollowing,
      followers: prevFollowers,
      isMutualFollow: prevMutual,
    };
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
  user.value = {
    ...u,
    incomingFollowStatus: accept ? 'accepted' : 'none',
    following: accept ? u.following + 1 : u.following,
    isMutualFollow: accept && u.followStatus === 'accepted' ? true : u.isMutualFollow,
  };

  try {
    const res = accept
      ? await acceptFollowRequest(u.id)
      : await rejectFollowRequest(u.id);
    if (user.value) {
      user.value = {
        ...user.value,
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
      };
    }
    contactsStore.applyFollowUpdate(u.id, {
      followStatus: res.followStatus,
      incomingFollowStatus: res.incomingFollowStatus,
      isFollowing: res.isFollowing,
      isMutualFollow: res.isMutualFollow,
    });
    void fetchNotifications(true);
    notify.success(accept ? `درخواست ${u.name} تایید شد` : 'درخواست رد شد');
  } catch {
    user.value = {
      ...u,
      incomingFollowStatus: prevIncoming,
      following: prevFollowing,
      isMutualFollow: prevMutual,
    };
    notify.error('ثبت پاسخ با خطا مواجه شد');
  } finally {
    followBusy.value = false;
  }
}
</script>

<template>
  <ProfileView
    v-if="user && (auth.isAuthenticated.value || hasPublicWishlist)"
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
