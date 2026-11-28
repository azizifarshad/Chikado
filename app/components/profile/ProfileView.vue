<script lang="ts" setup>
import IconCog from '~icons/mdi/cog-outline';
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconPencil from '~icons/mdi/pencil-outline';
import IconChevronLeft from '~icons/mdi/chevron-left';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCheck from '~icons/mdi/check';
import IconStar from '~icons/mdi/star';
import IconLock from '~icons/mdi/lock-outline';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconTrash from '~icons/mdi/delete-outline';
import FollowListModal, { type FollowListTab } from '~/components/profile/FollowListModal.vue';
import CloseFriendsModal from '~/components/wishlist/CloseFriendsModal.vue';
import type { HeaderUser, ReservedItem, UserWishlistSummary, WishlistItem, WishlistVisibility } from '~~/shared/types';

const props = defineProps<{
  user: HeaderUser;
  wishlist: WishlistItem[];
  wishlistCount: number;
  wishlists?: UserWishlistSummary[];
  /** فقط وقتی isOwner=true استفاده می‌شود */
  reserved?: ReservedItem[];
  reservedCount?: number;
  /** true = پروفایل خودم | false = پروفایل دیگران */
  isOwner: boolean;
  followBusy?: boolean;
}>();

const emit = defineEmits<{
  (e: 'edit'): void;
  (e: 'toggle-follow'): void;
  (e: 'respond-incoming', accept: boolean): void;
  (e: 'back'): void;
}>();

const { unreadCount, pendingFollowRequestCount } = useNotifications();
const { updateWishlistTitle, deleteWishlist } = useWishlist();
const notify = useNotify();

const fa = (n: number) => n.toLocaleString('fa-IR');

const localFollowers = ref(props.user.followers);
const localFollowing = ref(props.user.following);
const localRequests = ref(props.user.pendingFollowRequestsCount ?? 0);

watch(
  () => props.user.followers,
  (val) => {
    localFollowers.value = val;
  }
);
watch(
  () => props.user.following,
  (val) => {
    localFollowing.value = val;
  }
);
watch(
  () => [props.user.pendingFollowRequestsCount, pendingFollowRequestCount.value] as const,
  ([fromUser, fromNotifs]) => {
    localRequests.value = props.isOwner
      ? Math.max(fromUser ?? 0, fromNotifs)
      : 0;
  },
  { immediate: true }
);

const followModalOpen = ref(false);
const followModalTab = ref<FollowListTab>('followers');

function openFollowModal(tab: FollowListTab) {
  followModalTab.value = tab;
  followModalOpen.value = true;
}

function handleCountsUpdated(payload: { followers?: number; following?: number; requests?: number }) {
  if (typeof payload.followers === 'number') {
    localFollowers.value = payload.followers;
  }
  if (typeof payload.following === 'number') {
    localFollowing.value = payload.following;
  }
  if (typeof payload.requests === 'number') {
    localRequests.value = payload.requests;
  }
}

const effectiveFollowStatus = computed(() => {
  if (props.user.followStatus) return props.user.followStatus;
  return props.user.isFollowing ? 'accepted' : 'none';
});

const followButtonLabel = computed(() => {
  if (effectiveFollowStatus.value === 'accepted') return 'دنبال می‌کنید';
  if (effectiveFollowStatus.value === 'pending') return 'درخواست ارسال شد';
  return 'دنبال کردن';
});

const wishlistTitle = computed(() =>
  props.isOwner ? 'ویش لیست من' : `ویش لیست ${props.user.name}`,
);
const wishlistBase = computed(() =>
  props.isOwner ? '/profile/wishlist' : `/users/${props.user.id}/wishlist`,
);

const displayedWishlists = computed<UserWishlistSummary[]>(() => {
  if (props.wishlists) return props.wishlists;
  if (props.wishlist.length || props.wishlistCount > 0 || props.isOwner || effectiveFollowStatus.value === 'accepted') {
    return [
      {
        id: 'default',
        title: props.isOwner ? 'ویش لیست من' : `ویش لیست ${props.user.name}`,
        visibility: 'followers',
        itemCount: props.wishlistCount,
        items: props.wishlist,
      },
    ];
  }
  return [];
});

const closeFriendsModalOpen = ref(false);
const editingVisibility = ref<WishlistVisibility | null>(null);
const editingTitleInput = ref('');
const renamingBusy = ref(false);
const deletingWishlistTarget = ref<UserWishlistSummary | null>(null);
const deletingWishlistBusy = ref(false);

async function confirmDeleteWishlist() {
  const target = deletingWishlistTarget.value;
  if (!target || deletingWishlistBusy.value) return;
  deletingWishlistBusy.value = true;
  try {
    const ok = await deleteWishlist(target.visibility);
    if (!ok) {
      notify.error('حذف ویش‌لیست انجام نشد');
      return;
    }
    deletingWishlistTarget.value = null;
    await refreshNuxtData();
    notify.success('ویش‌لیست پاک شد');
  } finally {
    deletingWishlistBusy.value = false;
  }
}

function startEditTitle(w: UserWishlistSummary) {
  editingVisibility.value = w.visibility;
  editingTitleInput.value = w.title;
}

function cancelEditTitle() {
  editingVisibility.value = null;
  editingTitleInput.value = '';
}

async function saveEditTitle(w: UserWishlistSummary) {
  const nextTitle = editingTitleInput.value.trim();
  if (!nextTitle || renamingBusy.value) return;
  renamingBusy.value = true;
  try {
    const updated = await updateWishlistTitle(w.visibility, nextTitle);
    if (updated) {
      w.title = updated.title;
    }
    editingVisibility.value = null;
    notify.success('عنوان ویش‌لیست ذخیره شد');
  } catch {
    notify.error('ویرایش عنوان ویش‌لیست انجام نشد');
  } finally {
    renamingBusy.value = false;
  }
}

const confirmUnfollowOpen = ref(false);

function handleFollowButtonClick() {
  if (effectiveFollowStatus.value === 'none') {
    emit('toggle-follow');
    return;
  }
  confirmUnfollowOpen.value = true;
}

function confirmUnfollow() {
  confirmUnfollowOpen.value = false;
  emit('toggle-follow');
}

const unfollowDialogTitle = computed(() =>
  effectiveFollowStatus.value === 'pending' ? 'لغو درخواست دنبال کردن' : 'لغو دنبال کردن'
);

const unfollowDialogMessage = computed(() =>
  effectiveFollowStatus.value === 'pending'
    ? `آیا مطمئن هستید که می‌خواهید درخواست دنبال کردن ${props.user.name} را لغو کنید؟`
    : `آیا مطمئن هستید که می‌خواهید دنبال کردن ${props.user.name} را متوقف کنید؟`
);

const unfollowDialogConfirmText = computed(() =>
  effectiveFollowStatus.value === 'pending' ? 'بله، لغو شود' : 'بله، لغو دنبال کردن'
);

const iconBtn =
  'flex h-9 w-9 items-center justify-center rounded-full bg-white/80 text-primary-700 backdrop-blur-sm transition active:scale-90 hover:bg-white';
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-28">
    <div class="mx-auto w-full max-w-4xl sm:px-4 md:px-6 sm:py-6">
      <!-- Cover -->
      <div
        class="relative z-0 h-56 w-full flex-shrink-0 overflow-hidden rounded-b-[2.5rem] bg-box-secondary sm:h-64 sm:rounded-3xl md:h-80 shadow-sm"
      >
        <img :src="user.cover" alt="" class="h-full w-full object-cover" />

        <!-- RTL: اولین فرزند سمت راست است -->
        <div class="absolute inset-x-4 top-4 sm:inset-x-6 sm:top-6 flex items-center justify-between">
          <button v-if="isOwner" type="button" :class="iconBtn" aria-label="تنظیمات" @click="emit('edit')">
            <IconCog class="h-5 w-5" />
          </button>
          <button v-else type="button" :class="iconBtn" aria-label="بازگشت" @click="emit('back')">
            <IconChevronRight class="h-5 w-5" />
          </button>

          <!-- زنگوله اعلان‌ها -->
          <NuxtLink
            v-if="isOwner"
            to="/notifications"
            :class="iconBtn"
            class="relative"
            aria-label="اعلان‌ها"
            title="اعلان‌ها"
          >
            <IconBell class="h-5 w-5" />
            <span
              v-if="unreadCount > 0"
              class="absolute -top-1 -right-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-accent-500 px-1 text-[10px] font-bold text-white shadow"
            >
              {{ unreadCount > 9 ? '+9' : unreadCount }}
            </span>
          </NuxtLink>
          <button v-else type="button" :class="iconBtn" aria-label="بیشتر">
            <IconDots class="h-5 w-5" />
          </button>
        </div>
      </div>

      <!-- Avatar + identity -->
      <div class="relative z-10 -mt-12 sm:-mt-14 flex flex-col items-center px-4">
        <img
          :src="user.avatar"
          alt=""
          class="h-24 w-24 sm:h-28 sm:w-28 rounded-full border-4 border-background-secondary bg-box-secondary object-cover shadow-md"
        />
        <div class="mt-3 flex items-center gap-2">
          <h1 class="text-xl sm:text-2xl font-bold text-primary-700">{{ user.name }}</h1>
          <span
            v-if="!isOwner && user.isMutualFollow"
            class="rounded-full bg-accent-100 px-2.5 py-0.5 text-[11px] font-semibold text-accent-600"
          >
            دوست متقابل ✦
          </span>
        </div>
        <p class="text-sm sm:text-base text-primary-400" dir="ltr">@{{ user.username }}</p>
        <p v-if="user.bio" class="mt-1.5 text-sm sm:text-base text-primary-400 text-center max-w-md">{{ user.bio }}</p>

        <div class="mt-4 flex items-center gap-2 text-sm sm:text-base text-primary-400">
          <!-- دنبال‌کننده‌های مشترک (فقط دیگران) -->
          <span v-if="!isOwner && user.mutualAvatars?.length" class="flex">
            <img
              v-for="(a, i) in user.mutualAvatars.slice(0, 3)"
              :key="i"
              :src="a"
              alt=""
              class="h-6 w-6 rounded-full border-2 border-background-secondary object-cover"
              :class="i ? '-mr-2' : ''"
            />
          </span>
          <button
            type="button"
            class="cursor-pointer transition hover:text-primary-700"
            @click="openFollowModal('followers')"
          >
            <b class="font-semibold text-primary-500">{{ fa(localFollowers) }}</b> دنبال کننده
          </button>
          <span class="h-1 w-1 rounded-full bg-primary-500" />
          <button
            type="button"
            class="cursor-pointer transition hover:text-primary-700"
            @click="openFollowModal('following')"
          >
            <b class="font-semibold text-primary-500">{{ fa(localFollowing) }}</b> دنبال شونده
          </button>
        </div>

        <!-- Incoming follow request banner on someone else's profile -->
        <div
          v-if="!isOwner && user.incomingFollowStatus === 'pending'"
          class="mt-4 flex w-full max-w-xs sm:max-w-sm flex-col items-center gap-2.5 rounded-2xl border border-accent-300/60 bg-box-primary p-3.5 text-center shadow-sm"
        >
          <p class="text-xs font-medium text-primary-600">
            {{ user.name }} برای شما درخواست دنبال کردن ارسال کرده است
          </p>
          <div class="flex w-full gap-2">
            <button
              type="button"
              :disabled="followBusy"
              class="flex flex-1 items-center justify-center gap-1 rounded-full bg-accent-500 py-2 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
              @click="emit('respond-incoming', true)"
            >
              <IconCheck class="h-4 w-4" />
              تایید درخواست
            </button>
            <button
              type="button"
              :disabled="followBusy"
              class="flex-1 rounded-full border border-box-300 bg-box-secondary py-2 text-xs font-medium text-primary-500 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
              @click="emit('respond-incoming', false)"
            >
              رد
            </button>
          </div>
        </div>

        <div v-if="isOwner" class="mt-5 flex w-full max-w-xs sm:max-w-sm flex-col gap-2.5">
          <button
            type="button"
            class="flex w-full items-center justify-center gap-1.5 rounded-full border border-box-300 bg-box-primary py-2.5 sm:py-3 text-sm font-medium text-primary-500 transition-all duration-200 hover:bg-box-secondary hover:shadow-sm active:scale-95"
            @click="emit('edit')"
          >
            <IconPencil class="h-4 w-4" />
            ویرایش پروفایل
          </button>

          <button
            v-if="localRequests > 0"
            type="button"
            class="flex w-full items-center justify-center gap-2 rounded-full bg-accent-500 py-2.5 text-xs sm:text-sm font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
            @click="openFollowModal('requests')"
          >
            <span>درخواست‌های دنبال کردن در انتظار تایید</span>
            <span class="rounded-full bg-white/25 px-2 py-0.5 text-xs font-bold">
              {{ fa(localRequests) }}
            </span>
          </button>
        </div>

        <button
          v-else
          type="button"
          :disabled="followBusy"
          class="mt-4 w-full max-w-xs sm:max-w-sm rounded-full py-2.5 sm:py-3 text-sm font-medium transition-all duration-200 active:scale-95 shadow-sm disabled:opacity-70"
          :class="
            effectiveFollowStatus === 'accepted'
              ? 'border border-box-300 bg-box-primary text-primary-500 hover:bg-box-secondary'
              : effectiveFollowStatus === 'pending'
                ? 'border border-accent-300 bg-accent-100/70 text-accent-700 hover:bg-accent-100'
                : 'bg-black text-white hover:bg-neutral-800'
          "
          :aria-pressed="effectiveFollowStatus !== 'none'"
          @click="handleFollowButtonClick"
        >
          {{ followButtonLabel }}
        </button>
      </div>

      <!-- Wishlists -->
      <section
        v-for="w in displayedWishlists"
        :key="w.visibility"
        class="mt-8 sm:mt-10 border-t border-box-300/60 pt-5"
      >
        <div class="flex flex-wrap items-center justify-between gap-2 px-4 sm:px-0">
          <div class="flex min-w-0 flex-1 flex-wrap items-center gap-2">
            <template v-if="isOwner && editingVisibility === w.visibility">
              <form class="flex flex-wrap items-center gap-1.5" @submit.prevent="saveEditTitle(w)">
                <input
                  v-model="editingTitleInput"
                  type="text"
                  maxlength="200"
                  class="w-40 sm:w-52 rounded-xl border border-accent-500 bg-box-primary px-3 py-1.5 text-sm font-semibold text-primary-700 outline-none"
                />
                <button
                  type="submit"
                  :disabled="renamingBusy || !editingTitleInput.trim()"
                  class="rounded-full bg-accent-500 px-3 py-1 text-xs font-semibold text-white transition hover:bg-accent-600 disabled:opacity-50"
                >
                  ذخیره
                </button>
                <button
                  type="button"
                  class="rounded-full border border-box-300 px-3 py-1 text-xs text-primary-500 hover:bg-box-secondary"
                  @click="cancelEditTitle"
                >
                  انصراف
                </button>
              </form>
            </template>

            <template v-else>
              <h2 class="flex items-center gap-2 text-sm sm:text-base font-semibold text-primary-500">
                {{ w.title }}
                <span class="rounded-full bg-box-secondary px-2.5 py-0.5 text-xs font-normal text-primary-350">
                  {{ fa(w.itemCount) }}
                </span>
              </h2>

              <span
                class="inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-medium"
                :class="
                  w.visibility === 'close_friends'
                    ? 'bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                    : 'bg-box-secondary text-primary-400'
                "
              >
                <IconStar v-if="w.visibility === 'close_friends'" class="h-3 w-3" />
                <IconAccountGroup v-else class="h-3 w-3" />
                {{ w.visibility === 'close_friends' ? 'کلوز فرند' : 'دنبال‌کننده‌ها' }}
              </span>

              <button
                v-if="isOwner"
                type="button"
                class="flex h-7 w-7 items-center justify-center rounded-full text-primary-400 transition hover:bg-box-secondary hover:text-primary-700"
                aria-label="ویرایش عنوان ویش‌لیست"
                title="ویرایش عنوان"
                @click="startEditTitle(w)"
              >
                <IconPencil class="h-3.5 w-3.5" />
              </button>

              <button
                v-if="isOwner && (w.itemCount > 0 || w.id !== '00000000-0000-0000-0000-000000000000')"
                type="button"
                class="flex h-7 w-7 items-center justify-center rounded-full text-red-500/80 transition hover:bg-red-500/10 hover:text-red-600"
                aria-label="حذف ویش‌لیست"
                title="حذف ویش‌لیست"
                @click="deletingWishlistTarget = w"
              >
                <IconTrash class="h-3.5 w-3.5" />
              </button>
            </template>
          </div>

          <div class="flex items-center gap-2.5">
            <button
              v-if="isOwner && w.visibility === 'close_friends'"
              type="button"
              class="inline-flex items-center gap-1 rounded-full border border-emerald-500/40 bg-emerald-500/10 px-3 py-1 text-xs font-semibold text-emerald-600 dark:text-emerald-400 transition hover:bg-emerald-500/20 active:scale-95"
              @click="closeFriendsModalOpen = true"
            >
              <IconStar class="h-3.5 w-3.5" />
              مدیریت کلوز فرند
            </button>

            <NuxtLink
              :to="`${wishlistBase}?list=${w.visibility}`"
              class="flex items-center gap-0.5 text-xs sm:text-sm font-medium text-accent-500 hover:underline"
            >
              دیدن همه
              <IconChevronLeft class="h-4 w-4" />
            </NuxtLink>
          </div>
        </div>

        <!-- خودم: موبایل اسکرول افقی / تبلت و دسکتاپ گرید -->
        <div
          v-if="isOwner && w.items.length"
          class="mt-3 flex gap-3 overflow-x-auto px-4 pb-2 sm:grid sm:grid-cols-3 sm:gap-4 sm:overflow-visible sm:px-0 md:grid-cols-4 [&::-webkit-scrollbar]:hidden"
          style="scrollbar-width: none"
        >
          <NuxtLink
            v-for="item in w.items"
            :key="item.id"
            :to="`${wishlistBase}/${item.id}`"
            class="relative h-36 w-28 sm:h-auto sm:w-auto sm:aspect-[3/4] flex-shrink-0 overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition hover:scale-[1.02]"
          >
            <img :src="item.image" :alt="item.alt" class="h-full w-full object-cover" />
            <span
              v-if="item.isReserved"
              class="absolute right-2 top-2 rounded-full bg-black/60 px-2.5 py-0.5 text-[10px] font-medium text-white backdrop-blur-md shadow-sm"
            >
              رزرو شده
            </span>
          </NuxtLink>
        </div>

        <!-- دیگران: گرید ریسپانسیو -->
        <div
          v-else-if="w.items.length"
          class="mt-3 grid grid-cols-2 gap-3 px-4 sm:grid-cols-3 sm:gap-4 sm:px-0 md:grid-cols-4"
        >
          <NuxtLink
            v-for="item in w.items"
            :key="item.id"
            :to="`${wishlistBase}/${item.id}`"
            class="relative aspect-square overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition hover:scale-[1.02]"
          >
            <img :src="item.image" :alt="item.alt" class="h-full w-full object-cover" />
            <span
              v-if="item.isReserved"
              class="absolute right-2 top-2 rounded-full bg-black/60 px-2.5 py-0.5 text-[10px] font-medium text-white backdrop-blur-md shadow-sm"
            >
              رزرو شده
            </span>
          </NuxtLink>
        </div>

        <p v-else class="mt-6 text-center text-sm text-primary-350">هنوز کادویی به این ویش‌لیست اضافه نشده.</p>
      </section>

      <!-- Visitor without access to any wishlist -->
      <section
        v-if="!isOwner && !displayedWishlists.length"
        class="mt-8 sm:mt-10 border-t border-box-300/60 px-4 pt-8 text-center sm:px-0"
      >
        <div class="mx-auto flex max-w-sm flex-col items-center gap-2 rounded-3xl border border-box-300 bg-box-primary p-6 shadow-sm">
          <span class="flex h-11 w-11 items-center justify-center rounded-full bg-box-secondary text-primary-400">
            <IconLock class="h-5 w-5" />
          </span>
          <p class="text-sm font-semibold text-primary-700">ویش‌لیست خصوصی است</p>
          <p class="text-xs leading-5 text-primary-400">
            {{
              effectiveFollowStatus === 'pending'
                ? 'درخواست دنبال کردن شما در انتظار تایید است. پس از تایید می‌توانید ویش‌لیست را ببینید.'
                : 'برای مشاهده ویش‌لیست این کاربر باید او را دنبال کنید.'
            }}
          </p>
        </div>
      </section>

      <!-- رزرو شده توسط من — هرگز برای پروفایل دیگران رندر نمی‌شود -->
      <section v-if="isOwner && reserved?.length" class="mt-8 sm:mt-10">
        <div class="flex items-center justify-between px-4 sm:px-0">
          <h2 class="flex items-center gap-2 text-sm sm:text-base font-semibold text-primary-500">
            رزرو شده توسط من
            <span class="rounded-full bg-box-secondary px-2.5 py-0.5 text-xs font-normal text-primary-350">
              {{ fa(reservedCount ?? reserved.length) }}
            </span>
          </h2>
          <NuxtLink to="/profile/reserved" class="flex items-center gap-0.5 text-xs sm:text-sm font-medium text-accent-500 hover:underline">
            دیدن همه
            <IconChevronLeft class="h-4 w-4" />
          </NuxtLink>
        </div>

        <div
          class="mt-3 flex gap-3 overflow-x-auto px-4 pb-2 sm:grid sm:grid-cols-3 sm:gap-4 sm:overflow-visible sm:px-0 md:grid-cols-4 [&::-webkit-scrollbar]:hidden"
          style="scrollbar-width: none"
        >
          <div v-for="r in reserved" :key="r.id" class="w-28 flex-shrink-0 sm:w-auto">
            <div class="relative h-28 w-28 sm:h-auto sm:w-auto sm:aspect-square">
              <img :src="r.image" :alt="r.alt" class="h-full w-full rounded-2xl bg-box-secondary object-cover shadow-sm" />
              <img
                :src="r.reserverAvatar"
                alt=""
                class="absolute -right-1.5 -top-1.5 h-7 w-7 rounded-full border-2 border-background-secondary object-cover"
              />
            </div>
            <div class="mt-2 flex items-center justify-between gap-1">
              <p class="truncate text-sm font-medium text-primary-500">{{ r.title }}</p>
              <span class="max-w-[55%] truncate rounded-full bg-box-secondary px-2 py-0.5 text-[10px] text-primary-400">
                {{ r.status }}
              </span>
            </div>
          </div>
        </div>
      </section>
    </div>

    <FollowListModal
      :open="followModalOpen"
      :user-id="user.id"
      :is-owner="isOwner"
      :initial-tab="followModalTab"
      :followers-count="localFollowers"
      :following-count="localFollowing"
      :requests-count="localRequests"
      @close="followModalOpen = false"
      @counts-updated="handleCountsUpdated"
    />

    <CloseFriendsModal
      v-if="isOwner"
      :open="closeFriendsModalOpen"
      @close="closeFriendsModalOpen = false"
    />

    <div
      v-if="isOwner && deletingWishlistTarget"
      class="fixed inset-0 z-[110] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
      @click.self="deletingWishlistTarget = null"
    >
      <div
        dir="rtl"
        role="alertdialog"
        aria-modal="true"
        class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
      >
        <h3 class="text-base font-bold text-primary-700">حذف ویش‌لیست</h3>
        <p class="mt-2 text-xs leading-6 text-primary-400">
          تمام کادوهای داخل «{{ deletingWishlistTarget.title }}» حذف می‌شوند. مطمئن هستید؟
        </p>
        <div class="mt-5 flex gap-2.5">
          <button
            type="button"
            :disabled="deletingWishlistBusy"
            class="flex-1 rounded-full bg-red-600 py-2.5 text-xs font-semibold text-white transition hover:bg-red-700 active:scale-95 disabled:opacity-50"
            @click="confirmDeleteWishlist"
          >
            بله، حذف شود
          </button>
          <button
            type="button"
            class="flex-1 rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition active:scale-95"
            @click="deletingWishlistTarget = null"
          >
            انصراف
          </button>
        </div>
      </div>
    </div>

    <ConfirmDialog
      :open="confirmUnfollowOpen"
      :title="unfollowDialogTitle"
      :message="unfollowDialogMessage"
      :confirm-text="unfollowDialogConfirmText"
      :busy="followBusy"
      @confirm="confirmUnfollow"
      @cancel="confirmUnfollowOpen = false"
    />

    <BottomNav />
  </div>
</template>
