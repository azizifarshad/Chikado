<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconCheck from '~icons/mdi/check';
import IconTrash from '~icons/mdi/trash-can-outline';
import type { FollowUserItem } from '~~/shared/types';
import type { FollowActionResult } from '~/composables/useUsers';

export type FollowListTab = 'followers' | 'following' | 'requests';
export type FollowRequestsSubTab = 'received' | 'sent';

const props = defineProps<{
  open: boolean;
  userId: string;
  isOwner: boolean;
  initialTab: FollowListTab;
  followersCount: number;
  followingCount: number;
  requestsCount: number;
  sentRequestsCount?: number;
}>();

const emit = defineEmits<{
  (e: 'close'): void;
  (
    e: 'counts-updated',
    payload: { followers?: number; following?: number; requests?: number; sentRequests?: number }
  ): void;
}>();

const {
  currentUserId,
  getFollowers,
  getFollowing,
  getFollowRequests,
  getSentFollowRequests,
  setFollow,
  acceptFollowRequest,
  rejectFollowRequest,
  removeFollower,
} = useUsers();
const { fetchNotifications } = useNotifications();
const { followEventSeq } = useRealtime();
const notify = useNotify();

const activeTab = ref<FollowListTab>(props.initialTab);
const requestsSubTab = ref<FollowRequestsSubTab>('received');
const items = ref<FollowUserItem[]>([]);
const receivedRequests = ref<FollowUserItem[]>([]);
const sentRequests = ref<FollowUserItem[]>([]);
const requestsLoaded = ref(false);
const loading = ref(false);
const busyMap = ref<Record<string, boolean>>({});
const pendingAction = ref<{ type: 'unfollow' | 'remove-follower'; user: FollowUserItem } | null>(null);

const incomingCount = computed(() =>
  requestsLoaded.value ? receivedRequests.value.length : props.requestsCount
);
const outgoingCount = computed(() =>
  requestsLoaded.value ? sentRequests.value.length : (props.sentRequestsCount ?? 0)
);
const totalRequestsCount = computed(() => incomingCount.value + outgoingCount.value);

const displayedItems = computed(() => {
  if (activeTab.value !== 'requests') return items.value;
  return requestsSubTab.value === 'received' ? receivedRequests.value : sentRequests.value;
});

watch(
  () => [props.open, props.initialTab] as const,
  ([isOpen, tab]) => {
    if (isOpen) {
      activeTab.value = tab;
      requestsSubTab.value = 'received';
      requestsLoaded.value = false;
      void loadTab(tab);
    }
  },
  { immediate: true }
);

watch(followEventSeq, () => {
  if (props.open) {
    void loadTab(activeTab.value);
  }
});

function selectTab(tab: FollowListTab) {
  if (activeTab.value === tab) return;
  activeTab.value = tab;
  void loadTab(tab);
}

function selectRequestsSubTab(subTab: FollowRequestsSubTab) {
  requestsSubTab.value = subTab;
  if (!requestsLoaded.value && !loading.value) {
    void loadTab('requests');
  }
}

async function loadTab(tab: FollowListTab) {
  if (!props.open || !props.userId) return;
  loading.value = true;
  try {
    if (tab === 'followers') {
      items.value = await getFollowers(props.userId);
    } else if (tab === 'following') {
      items.value = await getFollowing(props.userId);
    } else if (props.isOwner) {
      const [received, sent] = await Promise.all([getFollowRequests(), getSentFollowRequests()]);
      receivedRequests.value = received;
      sentRequests.value = sent;
      requestsLoaded.value = true;
      emit('counts-updated', {
        requests: received.length,
        sentRequests: sent.length,
      });
    } else {
      receivedRequests.value = [];
      sentRequests.value = [];
      requestsLoaded.value = true;
    }
  } catch {
    notify.error('خطا در دریافت لیست');
  } finally {
    loading.value = false;
  }
}

function onToggleFollowUser(user: FollowUserItem) {
  if (busyMap.value[user.id] || user.id === currentUserId.value) return;
  if (user.followStatus !== 'none') {
    pendingAction.value = { type: 'unfollow', user };
    return;
  }
  void executeToggleFollowUser(user);
}

async function executeToggleFollowUser(user: FollowUserItem) {
  if (busyMap.value[user.id] || user.id === currentUserId.value) return;
  const prevStatus = user.followStatus;
  const prevIsFollowing = user.isFollowing;
  const nextFollow = prevStatus === 'none';

  busyMap.value[user.id] = true;
  user.followStatus = nextFollow ? 'pending' : 'none';
  user.isFollowing = false;

  try {
    const res = await setFollow(user.id, nextFollow);
    if (res) {
      user.followStatus = res.followStatus;
      user.isFollowing = res.isFollowing;
      user.isMutualFollow = res.isMutualFollow;

      if (nextFollow && res.followStatus === 'pending') {
        requestsLoaded.value = false;
        emit('counts-updated', { sentRequests: outgoingCount.value + 1 });
      } else if (!nextFollow && prevStatus === 'pending') {
        sentRequests.value = sentRequests.value.filter((i) => i.id !== user.id);
        emit('counts-updated', {
          sentRequests: requestsLoaded.value
            ? sentRequests.value.length
            : Math.max(0, outgoingCount.value - 1),
        });
      }

      if (props.isOwner && activeTab.value === 'following' && !nextFollow) {
        items.value = items.value.filter((i) => i.id !== user.id);
        emit('counts-updated', { following: Math.max(0, props.followingCount - 1) });
      }

      void refreshNuxtData();
      notify.success(
        nextFollow
          ? 'درخواست دنبال کردن ارسال شد'
          : prevStatus === 'pending'
            ? 'درخواست دنبال کردن لغو شد'
            : 'دنبال کردن متوقف شد'
      );
    }
  } catch {
    user.followStatus = prevStatus;
    user.isFollowing = prevIsFollowing;
    notify.error('به‌روزرسانی وضعیت دنبال کردن انجام نشد');
  } finally {
    busyMap.value[user.id] = false;
  }
}

async function onRespondRequest(user: FollowUserItem, accept: boolean) {
  if (busyMap.value[user.id]) return;
  busyMap.value[user.id] = true;
  const prevItems = [...receivedRequests.value];
  receivedRequests.value = receivedRequests.value.filter((i) => i.id !== user.id);

  try {
    const res: FollowActionResult = accept
      ? await acceptFollowRequest(user.id)
      : await rejectFollowRequest(user.id);
    emit('counts-updated', {
      followers: res.followers,
      following: res.following,
      requests: res.pendingFollowRequestsCount,
    });
    void fetchNotifications(true);
    void refreshNuxtData();
    notify.success(accept ? `درخواست ${user.name} تایید شد` : 'درخواست رد شد');
  } catch {
    receivedRequests.value = prevItems;
    notify.error('ثبت پاسخ با خطا مواجه شد');
  } finally {
    busyMap.value[user.id] = false;
  }
}

function onRemoveFollower(user: FollowUserItem) {
  if (busyMap.value[user.id]) return;
  pendingAction.value = { type: 'remove-follower', user };
}

async function confirmPendingAction() {
  const action = pendingAction.value;
  if (!action) return;
  pendingAction.value = null;
  if (action.type === 'unfollow') {
    await executeToggleFollowUser(action.user);
    return;
  }
  await executeRemoveFollower(action.user);
}

async function executeRemoveFollower(user: FollowUserItem) {
  if (busyMap.value[user.id]) return;
  busyMap.value[user.id] = true;
  const prevItems = [...items.value];
  items.value = items.value.filter((i) => i.id !== user.id);

  try {
    const res = await removeFollower(user.id);
    emit('counts-updated', {
      followers: res.followers,
      following: res.following,
      requests: res.pendingFollowRequestsCount,
    });
    void refreshNuxtData();
    notify.success('دنبال‌کننده حذف شد');
  } catch {
    items.value = prevItems;
    notify.error('حذف دنبال‌کننده انجام نشد');
  } finally {
    busyMap.value[user.id] = false;
  }
}
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <div
        v-if="open"
        class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 p-0 sm:p-4 backdrop-blur-sm"
        @click.self="emit('close')"
      >
        <div
          dir="rtl"
          class="flex max-h-[85vh] w-full flex-col overflow-hidden rounded-t-3xl border border-box-300 bg-background-secondary shadow-2xl sm:max-w-lg sm:rounded-3xl"
          role="dialog"
          aria-modal="true"
        >
          <!-- Header -->
          <div class="flex items-center justify-between border-b border-box-300 px-5 py-4">
            <h2 class="text-base font-bold text-primary-700">روابط و درخواست‌ها</h2>
            <button
              type="button"
              class="flex h-8 w-8 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90"
              aria-label="بستن"
              @click="emit('close')"
            >
              <IconClose class="h-4 w-4" />
            </button>
          </div>

          <!-- Tabs -->
          <div class="flex gap-1.5 border-b border-box-300 bg-box-primary px-4 py-2.5">
            <button
              type="button"
              class="flex-1 rounded-full py-2 text-xs font-semibold transition"
              :class="activeTab === 'followers' ? 'bg-accent-500 text-white shadow-sm' : 'text-primary-400 hover:bg-box-secondary'"
              @click="selectTab('followers')"
            >
              دنبال‌کننده ({{ followersCount.toLocaleString('fa-IR') }})
            </button>
            <button
              type="button"
              class="flex-1 rounded-full py-2 text-xs font-semibold transition"
              :class="activeTab === 'following' ? 'bg-accent-500 text-white shadow-sm' : 'text-primary-400 hover:bg-box-secondary'"
              @click="selectTab('following')"
            >
              دنبال‌شونده ({{ followingCount.toLocaleString('fa-IR') }})
            </button>
            <button
              v-if="isOwner"
              type="button"
              class="flex-1 rounded-full py-2 text-xs font-semibold transition"
              :class="activeTab === 'requests' ? 'bg-accent-500 text-white shadow-sm' : 'text-primary-400 hover:bg-box-secondary'"
              @click="selectTab('requests')"
            >
              درخواست‌ها ({{ totalRequestsCount.toLocaleString('fa-IR') }})
            </button>
          </div>

          <!-- Requests sub-tabs: 1. Received  2. Sent -->
          <div
            v-if="isOwner && activeTab === 'requests'"
            class="grid grid-cols-2 gap-2 border-b border-box-300 bg-box-secondary/60 px-4 py-2"
          >
            <button
              type="button"
              class="rounded-xl py-2 text-xs font-semibold transition"
              :class="
                requestsSubTab === 'received'
                  ? 'bg-box-primary text-accent-500 shadow-sm ring-1 ring-box-300'
                  : 'text-primary-400 opacity-75 hover:opacity-100'
              "
              @click="selectRequestsSubTab('received')"
            >
              درخواست‌های دریافتی ({{ incomingCount.toLocaleString('fa-IR') }})
            </button>
            <button
              type="button"
              class="rounded-xl py-2 text-xs font-semibold transition"
              :class="
                requestsSubTab === 'sent'
                  ? 'bg-box-primary text-accent-500 shadow-sm ring-1 ring-box-300'
                  : 'text-primary-400 opacity-75 hover:opacity-100'
              "
              @click="selectRequestsSubTab('sent')"
            >
              درخواست‌های ارسالی ({{ outgoingCount.toLocaleString('fa-IR') }})
            </button>
          </div>

          <!-- Body -->
          <div class="flex-1 overflow-y-auto p-4">
            <div v-if="loading" class="flex justify-center py-10">
              <div class="h-8 w-8 animate-spin rounded-full border-4 border-box-300 border-t-accent-500"></div>
            </div>

            <ul v-else-if="displayedItems.length" class="flex flex-col gap-2">
              <li
                v-for="item in displayedItems"
                :key="item.id"
                class="flex items-center justify-between gap-2 rounded-2xl border border-box-300/60 bg-box-primary p-3"
              >
                <NuxtLink
                  :to="`/users/${item.id}`"
                  class="flex min-w-0 flex-1 items-center gap-3"
                  @click="emit('close')"
                >
                  <img
                    :src="item.avatar"
                    alt=""
                    class="h-11 w-11 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
                  />
                  <div class="min-w-0">
                    <p class="truncate text-sm font-semibold text-primary-700">{{ item.name }}</p>
                    <p class="truncate text-xs text-primary-400" dir="ltr" style="text-align: right">
                      @{{ item.username }}
                    </p>
                  </div>
                </NuxtLink>

                <!-- Received requests tab actions -->
                <div
                  v-if="activeTab === 'requests' && requestsSubTab === 'received'"
                  class="flex shrink-0 items-center gap-1.5"
                >
                  <button
                    type="button"
                    :disabled="busyMap[item.id]"
                    class="flex items-center gap-1 rounded-full bg-accent-500 px-3 py-1.5 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
                    @click="onRespondRequest(item, true)"
                  >
                    <IconCheck class="h-3.5 w-3.5" />
                    تایید
                  </button>
                  <button
                    type="button"
                    :disabled="busyMap[item.id]"
                    class="rounded-full border border-box-300 bg-box-secondary px-3 py-1.5 text-xs font-medium text-primary-500 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
                    @click="onRespondRequest(item, false)"
                  >
                    رد
                  </button>
                </div>

                <!-- Sent requests tab actions -->
                <div
                  v-else-if="activeTab === 'requests' && requestsSubTab === 'sent'"
                  class="flex shrink-0 items-center gap-1.5"
                >
                  <span class="hidden sm:inline-block rounded-full bg-box-secondary px-2.5 py-1 text-[11px] font-medium text-primary-400">
                    در انتظار تایید
                  </span>
                  <button
                    type="button"
                    :disabled="busyMap[item.id]"
                    class="rounded-full border border-red-500/40 bg-red-500/10 px-3 py-1.5 text-xs font-medium text-red-500 transition hover:bg-red-500/15 active:scale-95 disabled:opacity-50"
                    @click="onToggleFollowUser(item)"
                  >
                    لغو درخواست
                  </button>
                </div>

                <!-- Followers / Following actions -->
                <div v-else class="flex shrink-0 items-center gap-1.5">
                  <button
                    v-if="item.id !== currentUserId"
                    type="button"
                    :disabled="busyMap[item.id]"
                    class="rounded-full px-3 py-1.5 text-xs font-semibold transition active:scale-95 disabled:opacity-50"
                    :class="getFollowStateClass(item, 'dark')"
                    @click="onToggleFollowUser(item)"
                  >
                    {{ getFollowStateLabel(item) }}
                  </button>
                  <button
                    v-if="isOwner && activeTab === 'followers'"
                    type="button"
                    :disabled="busyMap[item.id]"
                    class="flex h-8 w-8 items-center justify-center rounded-full text-primary-400 transition hover:bg-box-secondary hover:text-red-500 active:scale-90"
                    aria-label="حذف دنبال‌کننده"
                    title="حذف دنبال‌کننده"
                    @click="onRemoveFollower(item)"
                  >
                    <IconTrash class="h-4 w-4" />
                  </button>
                </div>
              </li>
            </ul>

            <p v-else class="py-10 text-center text-xs text-primary-400">
              {{
                activeTab === 'requests'
                  ? requestsSubTab === 'received'
                    ? 'درخواست دنبال کردن جدیدی دریافت نشده است.'
                    : 'درخواست ارسالی در انتظار تاییدی وجود ندارد.'
                  : activeTab === 'followers'
                    ? 'هنوز دنبال‌کننده‌ای ثبت نشده است.'
                    : 'هنوز کاربری را دنبال نمی‌کنید.'
              }}
            </p>
          </div>
        </div>
      </div>
    </Teleport>

    <ConfirmDialog
      :open="pendingAction !== null"
      :title="
        pendingAction?.type === 'remove-follower'
          ? 'حذف دنبال‌کننده'
          : pendingAction?.user.followStatus === 'pending'
            ? 'لغو درخواست دنبال کردن'
            : 'لغو دنبال کردن'
      "
      :message="
        pendingAction?.type === 'remove-follower'
          ? `آیا مطمئن هستید که می‌خواهید ${pendingAction?.user.name} را از دنبال‌کننده‌ها حذف کنید؟`
          : pendingAction?.user.followStatus === 'pending'
            ? `آیا مطمئن هستید که می‌خواهید درخواست دنبال کردن ${pendingAction?.user.name} را لغو کنید؟`
            : `آیا مطمئن هستید که می‌خواهید دنبال کردن ${pendingAction?.user.name} را متوقف کنید؟`
      "
      :confirm-text="
        pendingAction?.type === 'remove-follower'
          ? 'بله، حذف شود'
          : pendingAction?.user.followStatus === 'pending'
            ? 'بله، لغو شود'
            : 'بله، لغو دنبال کردن'
      "
      @confirm="confirmPendingAction"
      @cancel="pendingAction = null"
    />
  </ClientOnly>
</template>
