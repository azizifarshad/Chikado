<script lang="ts" setup>
import IconCog from '~icons/mdi/cog-outline';
import IconShare from '~icons/mdi/share-variant-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconPencil from '~icons/mdi/pencil-outline';
import IconChevronLeft from '~icons/mdi/chevron-left';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCheck from '~icons/mdi/check';
import IconStar from '~icons/mdi/star';
import IconLock from '~icons/mdi/lock-outline';
import IconEarth from '~icons/mdi/earth';
import IconTrash from '~icons/mdi/delete-outline';
import FollowListModal, { type FollowListTab } from '~/components/profile/FollowListModal.vue';
import InviteProfileModal from '~/components/profile/InviteProfileModal.vue';
import CloseFriendsModal from '~/components/wishlist/CloseFriendsModal.vue';
import { formatIsoToJFull } from '~/utils/jalali';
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

const { pendingFollowRequestCount } = useNotifications();
const { updateWishlistTitle, updateWishlistPrivacy, deleteWishlist } = useWishlist();
const notify = useNotify();

const fa = (n: number) => n.toLocaleString('fa-IR');

const localFollowers = ref(props.user.followers);
const localFollowing = ref(props.user.following);
const localRequests = ref(props.user.pendingFollowRequestsCount ?? 0);
const localSentRequests = ref(props.user.sentFollowRequestsCount ?? 0);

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
  () => props.user.sentFollowRequestsCount,
  (val) => {
    localSentRequests.value = props.isOwner ? (val ?? 0) : 0;
  },
  { immediate: true }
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
const privateFollowPopupOpen = ref(false);
const inviteModalOpen = ref(false);

function openFollowModal(tab: FollowListTab) {
  if (!props.isOwner) {
    privateFollowPopupOpen.value = true;
    return;
  }
  followModalTab.value = tab;
  followModalOpen.value = true;
}

function handleCountsUpdated(payload: {
  followers?: number;
  following?: number;
  requests?: number;
  sentRequests?: number;
}) {
  if (typeof payload.followers === 'number') {
    localFollowers.value = payload.followers;
  }
  if (typeof payload.following === 'number') {
    localFollowing.value = payload.following;
  }
  if (typeof payload.requests === 'number') {
    localRequests.value = payload.requests;
  }
  if (typeof payload.sentRequests === 'number') {
    localSentRequests.value = payload.sentRequests;
  }
}

const effectiveFollowStatus = computed(() => resolveOutgoingFollowStatus(props.user));

const followButtonLabel = computed(() => getFollowStateLabel(props.user));

const wishlistTitle = computed(() =>
  props.isOwner ? 'لیست کادو من' : 'لیست کادو',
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
        title: props.isOwner ? 'لیست کادو من' : 'لیست کادو',
        visibility: 'followers',
        itemCount: props.wishlistCount,
        items: props.wishlist,
        isPublic: false,
      },
    ];
  }
  return [];
});

const showLockedFollowersWishlist = computed(() =>
  !props.isOwner
  && !!props.user.hasLockedWishlist
  && !displayedWishlists.value.some((w) => w.visibility === 'followers'),
);

const lockedPlaceholderCards = [
  {
    id: 1,
    base: '#f5efe6',
    shape1: '#e07a5f',
    shape2: '#3d405b',
    shape3: '#d4a373',
    label: 'هدیه انتخابی',
  },
  {
    id: 2,
    base: '#e9eef2',
    shape1: '#355070',
    shape2: '#84a59d',
    shape3: '#b56576',
    label: 'کادوی تولد',
  },
  {
    id: 3,
    base: '#efe9e1',
    shape1: '#588157',
    shape2: '#bc6c25',
    shape3: '#a3b18a',
    label: 'لیست هدیه',
  },
  {
    id: 4,
    base: '#ecebf3',
    shape1: '#4a4e69',
    shape2: '#c9ada7',
    shape3: '#9a8c98',
    label: 'هدیه ویژه',
  },
  {
    id: 5,
    base: '#f2ebe9',
    shape1: '#8b6b45',
    shape2: '#286970',
    shape3: '#d8a47f',
    label: 'آیتم رزروی',
  },
];

const closeFriendsModalOpen = ref(false);
const editingVisibility = ref<WishlistVisibility | null>(null);
const editingTitleInput = ref('');
const renamingBusy = ref(false);
const privacyBusy = ref(false);
const deletingWishlistTarget = ref<UserWishlistSummary | null>(null);
const deletingWishlistBusy = ref(false);
const openMenuVisibility = ref<WishlistVisibility | null>(null);

function toggleWishlistMenu(visibility: WishlistVisibility) {
  openMenuVisibility.value = openMenuVisibility.value === visibility ? null : visibility;
}

function handleOpenEditTitle(w: UserWishlistSummary) {
  openMenuVisibility.value = null;
  startEditTitle(w);
}

function handleOpenCloseFriends() {
  openMenuVisibility.value = null;
  closeFriendsModalOpen.value = true;
}

function handleOpenDeleteWishlist(w: UserWishlistSummary) {
  openMenuVisibility.value = null;
  deletingWishlistTarget.value = w;
}

async function handleTogglePrivacy(w: UserWishlistSummary) {
  if (w.visibility !== 'followers' || privacyBusy.value) return;
  openMenuVisibility.value = null;
  privacyBusy.value = true;
  const nextPublic = !w.isPublic;
  try {
    const updated = await updateWishlistPrivacy(w.visibility, nextPublic);
    if (updated) {
      w.isPublic = updated.isPublic;
      await refreshNuxtData();
      notify.success(
        updated.isPublic
          ? 'لیست کادو شما عمومی شد و با لینک قابل مشاهده است'
          : 'لیست کادو شما خصوصی شد (فقط دنبال‌کننده‌ها می‌بینند)'
      );
    }
  } catch {
    notify.error('تغییر وضعیت لیست کادو انجام نشد');
  } finally {
    privacyBusy.value = false;
  }
}

const carouselRefs = ref<Partial<Record<WishlistVisibility, HTMLElement>>>({});
const carouselState = ref<Record<WishlistVisibility, { hasOverflow: boolean; canRight: boolean; canLeft: boolean }>>({
  followers: { hasOverflow: false, canRight: false, canLeft: false },
  close_friends: { hasOverflow: false, canRight: false, canLeft: false },
});

function setCarouselRef(visibility: WishlistVisibility, el: unknown) {
  if (el instanceof HTMLElement) {
    if (carouselRefs.value[visibility] !== el) {
      carouselRefs.value[visibility] = el;
      nextTick(() => updateCarouselState(visibility));
    }
  } else if (carouselRefs.value[visibility]) {
    delete carouselRefs.value[visibility];
  }
}

function updateCarouselState(visibility: WishlistVisibility) {
  const el = carouselRefs.value[visibility];
  if (!el) return;
  const maxScroll = Math.max(0, el.scrollWidth - el.clientWidth);
  const hasOverflow = maxScroll > 4;
  let next: { hasOverflow: boolean; canRight: boolean; canLeft: boolean };
  if (!hasOverflow) {
    next = { hasOverflow: false, canRight: false, canLeft: false };
  } else {
    const sl = el.scrollLeft;
    const atRight = sl > 1 ? sl >= maxScroll - 2 : sl >= -2;
    const atLeft = sl > 1 ? sl <= 2 : sl <= -(maxScroll - 2);
    next = {
      hasOverflow: true,
      canRight: !atRight,
      canLeft: !atLeft,
    };
  }
  const prev = carouselState.value[visibility];
  if (prev.hasOverflow !== next.hasOverflow || prev.canRight !== next.canRight || prev.canLeft !== next.canLeft) {
    carouselState.value[visibility] = next;
  }
}

function updateAllCarousels() {
  updateCarouselState('followers');
  updateCarouselState('close_friends');
}

function scrollCarousel(visibility: WishlistVisibility, direction: 'right' | 'left') {
  const el = carouselRefs.value[visibility];
  if (!el) return;
  const step = Math.max(220, Math.round(el.clientWidth * 0.72));
  el.scrollBy({
    left: direction === 'left' ? -step : step,
    behavior: 'smooth',
  });
}

function handleDocumentPointerDown(event: PointerEvent) {
  if (!openMenuVisibility.value) return;
  const target = event.target as HTMLElement | null;
  if (!target?.closest('[data-wishlist-menu]')) {
    openMenuVisibility.value = null;
  }
}

function handleDocumentKeyDown(event: KeyboardEvent) {
  if (event.key === 'Escape' && openMenuVisibility.value) {
    openMenuVisibility.value = null;
  }
}

watch(
  () => displayedWishlists.value.map((w) => w.items.length),
  () => {
    nextTick(updateAllCarousels);
  }
);

onMounted(() => {
  document.addEventListener('pointerdown', handleDocumentPointerDown);
  document.addEventListener('keydown', handleDocumentKeyDown);
  window.addEventListener('resize', updateAllCarousels);
  nextTick(updateAllCarousels);
});

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', handleDocumentPointerDown);
  document.removeEventListener('keydown', handleDocumentKeyDown);
  window.removeEventListener('resize', updateAllCarousels);
});

async function confirmDeleteWishlist() {
  const target = deletingWishlistTarget.value;
  if (!target || deletingWishlistBusy.value) return;
  deletingWishlistBusy.value = true;
  try {
    const ok = await deleteWishlist(target.visibility);
    if (!ok) {
      notify.error('حذف لیست کادو انجام نشد');
      return;
    }
    deletingWishlistTarget.value = null;
    await refreshNuxtData();
    notify.success('لیست کادو پاک شد');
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
    notify.success('عنوان لیست کادو ذخیره شد');
  } catch {
    notify.error('ویرایش عنوان لیست کادو انجام نشد');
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
  'flex h-9 w-9 items-center justify-center rounded-full bg-white/80 text-[#070707] backdrop-blur-sm transition active:scale-90 hover:bg-white';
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

          <button
            v-if="isOwner"
            type="button"
            :class="iconBtn"
            aria-label="دعوت دوستان و اشتراک‌گذاری پروفایل"
            title="دعوت دوستان"
            @click="inviteModalOpen = true"
          >
            <IconShare class="h-5 w-5" />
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
        <h1 class="mt-3 text-xl sm:text-2xl font-bold text-primary-700">{{ user.name }}</h1>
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
          :class="getFollowStateClass(props.user, 'dark')"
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
        <div class="flex items-center justify-between gap-2 px-4 sm:px-0">
          <div class="flex min-w-0 flex-1 items-center gap-2">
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

            <NuxtLink
              v-else
              :to="`${wishlistBase}?list=${w.visibility}`"
              class="group inline-flex min-w-0 items-center gap-1.5 text-sm sm:text-base font-semibold text-primary-500 transition hover:text-accent-500"
            >
              <span class="truncate">{{ w.title }}</span>
              <span
                class="inline-flex flex-shrink-0 items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-medium"
                :class="
                  w.visibility === 'close_friends'
                    ? 'bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                    : w.isPublic
                      ? 'bg-sky-500/15 text-sky-600 dark:text-sky-400'
                      : 'bg-box-secondary text-primary-400'
                "
              >
                <IconStar v-if="w.visibility === 'close_friends'" class="h-3 w-3" />
                <IconEarth v-else-if="w.isPublic" class="h-3 w-3" />
                <IconLock v-else class="h-3 w-3" />
                {{
                  w.visibility === 'close_friends'
                    ? 'دوستای خاص'
                    : w.isPublic
                      ? 'عمومی'
                      : 'خصوصی'
                }}
              </span>
              <IconChevronLeft class="h-4 w-4 flex-shrink-0 text-primary-350 transition group-hover:-translate-x-0.5 group-hover:text-accent-500" />
            </NuxtLink>
          </div>

          <div
            v-if="isOwner && editingVisibility !== w.visibility"
            class="relative flex-shrink-0"
            data-wishlist-menu
          >
            <button
              type="button"
              class="flex h-8 w-8 items-center justify-center rounded-full text-primary-500 transition hover:bg-box-secondary active:scale-95"
              aria-label="گزینه‌های لیست کادو"
              aria-haspopup="menu"
              :aria-expanded="openMenuVisibility === w.visibility"
              @click.stop="toggleWishlistMenu(w.visibility)"
            >
              <IconDots class="h-5 w-5" />
            </button>

            <Transition
              enter-active-class="transition duration-150 ease-out"
              enter-from-class="scale-95 opacity-0"
              enter-to-class="scale-100 opacity-100"
              leave-active-class="transition duration-100 ease-in"
              leave-from-class="scale-100 opacity-100"
              leave-to-class="scale-95 opacity-0"
            >
              <div
                v-if="openMenuVisibility === w.visibility"
                role="menu"
                class="absolute left-0 top-full z-30 mt-1.5 w-48 origin-top-left overflow-hidden rounded-2xl border border-box-300 bg-box-primary p-1.5 shadow-xl"
              >
                <button
                  type="button"
                  role="menuitem"
                  class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-primary-700 transition hover:bg-box-secondary"
                  @click="handleOpenEditTitle(w)"
                >
                  <IconPencil class="h-4 w-4 text-primary-400" />
                  <span>ویرایش عنوان</span>
                </button>

                <button
                  v-if="w.visibility === 'followers'"
                  type="button"
                  role="menuitem"
                  :disabled="privacyBusy"
                  class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium transition hover:bg-box-secondary disabled:opacity-50"
                  :class="w.isPublic ? 'text-amber-600 dark:text-amber-400' : 'text-sky-600 dark:text-sky-400'"
                  @click="handleTogglePrivacy(w)"
                >
                  <IconLock v-if="w.isPublic" class="h-4 w-4" />
                  <IconEarth v-else class="h-4 w-4" />
                  <span>{{ w.isPublic ? 'خصوصی کردن لیست' : 'عمومی کردن لیست' }}</span>
                </button>

                <button
                  v-if="w.visibility === 'close_friends'"
                  type="button"
                  role="menuitem"
                  class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-emerald-600 dark:text-emerald-400 transition hover:bg-emerald-500/10"
                  @click="handleOpenCloseFriends"
                >
                  <IconStar class="h-4 w-4" />
                  <span>مدیریت دوستای خاص</span>
                </button>

                <button
                  v-if="w.itemCount > 0 || w.id !== '00000000-0000-0000-0000-000000000000'"
                  type="button"
                  role="menuitem"
                  class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-red-600 transition hover:bg-red-500/10"
                  @click="handleOpenDeleteWishlist(w)"
                >
                  <IconTrash class="h-4 w-4" />
                  <span>حذف لیست کادو</span>
                </button>
              </div>
            </Transition>
          </div>
        </div>

        <!-- کاروسل آیتم‌ها با نام زیر تصویر و دکمه‌های اسکرول چپ/راست -->
        <div v-if="w.items.length" class="relative mt-3 px-4 sm:px-0">
          <div
            :ref="(el) => setCarouselRef(w.visibility, el)"
            class="flex gap-3 sm:gap-4 overflow-x-auto scroll-smooth pb-1 [&::-webkit-scrollbar]:hidden"
            style="scrollbar-width: none"
            @scroll="updateCarouselState(w.visibility)"
          >
            <NuxtLink
              v-for="item in w.items"
              :key="item.id"
              :to="`${wishlistBase}/${item.id}`"
              class="group flex w-32 sm:w-40 flex-shrink-0 flex-col"
            >
              <div class="relative aspect-[3/4] w-full overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition group-hover:scale-[1.02]">
                <img :src="item.image" :alt="item.alt" class="h-full w-full object-cover" />
                <span
                  v-if="!isOwner && item.isReserved"
                  class="absolute right-2 top-2 rounded-full bg-black/60 px-2.5 py-0.5 text-[10px] font-medium text-white backdrop-blur-md shadow-sm"
                >
                  رزرو شده
                </span>
              </div>
              <p
                class="mt-1.5 px-1 text-center text-xs sm:text-sm font-medium text-primary-600 truncate"
                :title="item.alt"
              >
                {{ item.alt }}
              </p>
            </NuxtLink>
          </div>

          <button
            v-if="carouselState[w.visibility].hasOverflow"
            type="button"
            :disabled="!carouselState[w.visibility].canRight"
            class="absolute right-1.5 sm:-right-3 top-[42%] z-20 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-full border border-box-300 bg-box-primary/95 text-primary-700 shadow-md backdrop-blur-sm transition hover:bg-box-primary active:scale-90 disabled:pointer-events-none disabled:opacity-35"
            aria-label="اسکرول به راست"
            @click="scrollCarousel(w.visibility, 'right')"
          >
            <IconChevronRight class="h-4 w-4" />
          </button>

          <button
            v-if="carouselState[w.visibility].hasOverflow"
            type="button"
            :disabled="!carouselState[w.visibility].canLeft"
            class="absolute left-1.5 sm:-left-3 top-[42%] z-20 flex h-8 w-8 -translate-y-1/2 items-center justify-center rounded-full border border-box-300 bg-box-primary/95 text-primary-700 shadow-md backdrop-blur-sm transition hover:bg-box-primary active:scale-90 disabled:pointer-events-none disabled:opacity-35"
            aria-label="اسکرول به چپ"
            @click="scrollCarousel(w.visibility, 'left')"
          >
            <IconChevronLeft class="h-4 w-4" />
          </button>
        </div>

        <p v-else class="mt-6 text-center text-sm text-primary-350">هنوز کادویی به این لیست کادو اضافه نشده.</p>
      </section>

      <!-- Locked blurred followers wishlist preview matching the real carousel layout -->
      <section
        v-if="showLockedFollowersWishlist"
        class="mt-8 sm:mt-10 border-t border-box-300/60 pt-5"
      >
        <div class="flex items-center justify-between gap-2 px-4 sm:px-0">
          <div class="inline-flex items-center gap-1.5 text-sm sm:text-base font-semibold text-primary-500 select-none">
            <span>لیست کادو</span>
            <IconLock class="h-4 w-4 text-primary-400" />
          </div>
          <span class="text-[11px] font-medium text-primary-400">
            {{
              effectiveFollowStatus === 'pending'
                ? 'در انتظار تایید'
                : 'فقط برای دنبال‌کننده‌ها'
            }}
          </span>
        </div>

        <div class="relative mt-3 px-4 sm:px-0">
          <div
            aria-hidden="true"
            class="pointer-events-none flex select-none gap-3 sm:gap-4 overflow-hidden pb-1"
          >
            <div
              v-for="card in lockedPlaceholderCards"
              :key="card.id"
              class="flex w-32 sm:w-40 flex-shrink-0 flex-col"
            >
              <div class="relative aspect-[3/4] w-full overflow-hidden rounded-2xl bg-box-secondary shadow-sm">
                <svg
                  viewBox="0 0 120 160"
                  preserveAspectRatio="xMidYMid slice"
                  class="h-full w-full blur-[6px] scale-110"
                >
                  <defs>
                    <filter :id="`locked-gift-blur-${card.id}`" x="-30%" y="-30%" width="160%" height="160%">
                      <feGaussianBlur stdDeviation="12" />
                    </filter>
                  </defs>
                  <rect width="120" height="160" :fill="card.base" />
                  <g :filter="`url(#locked-gift-blur-${card.id})`">
                    <circle cx="60" cy="64" r="34" :fill="card.shape1" opacity="0.88" />
                    <rect x="26" y="92" width="68" height="44" rx="16" :fill="card.shape2" opacity="0.82" />
                    <circle cx="90" cy="36" r="18" :fill="card.shape3" opacity="0.75" />
                  </g>
                </svg>
                <div class="absolute inset-0 bg-white/10 dark:bg-black/15"></div>
                <span class="absolute right-2 top-2 flex h-6 w-6 items-center justify-center rounded-full bg-black/45 text-white backdrop-blur-sm">
                  <IconLock class="h-3.5 w-3.5" />
                </span>
              </div>
              <p class="mt-1.5 px-1 text-center text-xs sm:text-sm font-medium text-primary-600 blur-[4px]">
                {{ card.label }}
              </p>
            </div>
          </div>

          <div class="pointer-events-none absolute inset-0 z-10 flex items-center justify-center px-4">
            <div class="pointer-events-auto flex max-w-xs flex-col items-center gap-1.5 rounded-2xl border border-box-300/80 bg-box-primary/85 px-4 py-3 text-center shadow-lg backdrop-blur-md">
              <p class="text-xs font-medium leading-5 text-primary-600">
                {{
                  effectiveFollowStatus === 'pending'
                    ? 'درخواست دنبال کردن شما در انتظار تایید است.'
                    : 'برای مشاهده کادوها باید این کاربر را دنبال کنید.'
                }}
              </p>
              <button
                v-if="effectiveFollowStatus === 'none'"
                type="button"
                :disabled="followBusy"
                class="rounded-full bg-accent-500 px-4 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
                @click="emit('toggle-follow')"
              >
                دنبال کردن
              </button>
            </div>
          </div>
        </div>
      </section>

      <!-- Visitor without access to any wishlist (when target has no followers wishlist items) -->
      <section
        v-else-if="!isOwner && !displayedWishlists.length"
        class="mt-8 sm:mt-10 border-t border-box-300/60 px-4 pt-8 text-center sm:px-0"
      >
        <div class="mx-auto flex max-w-sm flex-col items-center gap-2 rounded-3xl border border-box-300 bg-box-primary p-6 shadow-sm">
          <span class="flex h-11 w-11 items-center justify-center rounded-full bg-box-secondary text-primary-400">
            <IconLock class="h-5 w-5" />
          </span>
          <p class="text-sm font-semibold text-primary-700">لیست کادو خصوصی است</p>
          <p class="text-xs leading-5 text-primary-400">
            {{
              effectiveFollowStatus === 'pending'
                ? 'درخواست دنبال کردن شما در انتظار تایید است. پس از تایید می‌توانید لیست کادو را ببینید.'
                : 'برای مشاهده لیست کادو این کاربر باید او را دنبال کنید.'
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
          <NuxtLink
            v-for="r in reserved"
            :key="r.id"
            :to="r.ownerId ? `/users/${r.ownerId}/wishlist/${r.id}` : '/profile/reserved'"
            class="group block w-28 flex-shrink-0 sm:w-auto transition active:scale-[0.98]"
          >
            <div class="relative h-28 w-28 sm:h-auto sm:w-auto sm:aspect-square overflow-hidden rounded-2xl bg-box-secondary shadow-sm">
              <img :src="r.image" :alt="r.alt" class="h-full w-full object-cover transition duration-300 group-hover:scale-105" />
              <img
                :src="r.reserverAvatar"
                alt=""
                class="absolute right-1.5 top-1.5 h-7 w-7 rounded-full border-2 border-background-secondary object-cover"
              />
            </div>
            <div class="mt-2 flex items-center justify-between gap-1">
              <p class="truncate text-sm font-medium text-primary-500 transition group-hover:text-accent-500">{{ r.title }}</p>
              <span class="max-w-[55%] truncate rounded-full bg-box-secondary px-2 py-0.5 text-[10px] text-primary-400">
                {{ r.targetDate ? formatIsoToJFull(r.targetDate) : r.status }}
              </span>
            </div>
          </NuxtLink>
        </div>
      </section>
    </div>

    <FollowListModal
      v-if="isOwner"
      :open="followModalOpen"
      :user-id="user.id"
      :is-owner="isOwner"
      :initial-tab="followModalTab"
      :followers-count="localFollowers"
      :following-count="localFollowing"
      :requests-count="localRequests"
      :sent-requests-count="localSentRequests"
      @close="followModalOpen = false"
      @counts-updated="handleCountsUpdated"
    />

    <ClientOnly>
      <Teleport to="body">
        <div
          v-if="!isOwner && privateFollowPopupOpen"
          class="fixed inset-0 z-[110] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
          @click.self="privateFollowPopupOpen = false"
        >
          <div
            dir="rtl"
            role="dialog"
            aria-modal="true"
            class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 text-center shadow-2xl"
          >
            <p class="text-base font-bold leading-7 text-primary-700">
              دوست شماست ؟!
              <br />
              دوست شما دوست ما نخواهد بود.
            </p>
            <button
              type="button"
              class="mt-5 w-full rounded-full bg-accent-500 py-2.5 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95"
              @click="privateFollowPopupOpen = false"
            >
              باشه
            </button>
          </div>
        </div>
      </Teleport>
    </ClientOnly>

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
        <h3 class="text-base font-bold text-primary-700">حذف لیست کادو</h3>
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

    <InviteProfileModal
      v-if="isOwner"
      :open="inviteModalOpen"
      :user-id="user.id"
      :user-name="user.name"
      :username="user.username"
      @close="inviteModalOpen = false"
    />

    <BottomNav />
  </div>
</template>
