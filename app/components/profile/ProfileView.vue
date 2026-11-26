<script lang="ts" setup>
import IconCog from '~icons/mdi/cog-outline';
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconPencil from '~icons/mdi/pencil-outline';
import IconChevronLeft from '~icons/mdi/chevron-left';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCheck from '~icons/mdi/check';
import FollowListModal, { type FollowListTab } from '~/components/profile/FollowListModal.vue';
import type { HeaderUser, ReservedItem, WishlistItem } from '~~/shared/types';

const props = defineProps<{
  user: HeaderUser;
  wishlist: WishlistItem[];
  wishlistCount: number;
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
          @click="emit('toggle-follow')"
        >
          {{ followButtonLabel }}
        </button>
      </div>

      <!-- Wishlist -->
      <section class="mt-8 sm:mt-10 border-t border-box-300/60 pt-5">
        <div class="flex items-center justify-between px-4 sm:px-0">
          <h2 class="flex items-center gap-2 text-sm sm:text-base font-semibold text-primary-500">
            {{ wishlistTitle }}
            <span class="rounded-full bg-box-secondary px-2.5 py-0.5 text-xs font-normal text-primary-350">
              {{ fa(wishlistCount) }}
            </span>
          </h2>
          <NuxtLink :to="wishlistBase" class="flex items-center gap-0.5 text-xs sm:text-sm font-medium text-accent-500 hover:underline">
            دیدن همه
            <IconChevronLeft class="h-4 w-4" />
          </NuxtLink>
        </div>

        <!-- خودم: موبایل اسکرول افقی / تبلت و دسکتاپ گرید -->
        <div
          v-if="isOwner && wishlist.length"
          class="mt-3 flex gap-3 overflow-x-auto px-4 pb-2 sm:grid sm:grid-cols-3 sm:gap-4 sm:overflow-visible sm:px-0 md:grid-cols-4 [&::-webkit-scrollbar]:hidden"
          style="scrollbar-width: none"
        >
          <NuxtLink
            v-for="item in wishlist"
            :key="item.id"
            :to="`${wishlistBase}/${item.id}`"
            class="h-36 w-28 sm:h-auto sm:w-auto sm:aspect-[3/4] flex-shrink-0 overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition hover:scale-[1.02]"
          >
            <img :src="item.image" :alt="item.alt" class="h-full w-full object-cover" />
          </NuxtLink>
        </div>

        <!-- دیگران: گرید ریسپانسیو -->
        <div
          v-else-if="wishlist.length"
          class="mt-3 grid grid-cols-2 gap-3 px-4 sm:grid-cols-3 sm:gap-4 sm:px-0 md:grid-cols-4"
        >
          <NuxtLink
            v-for="item in wishlist"
            :key="item.id"
            :to="`${wishlistBase}/${item.id}`"
            class="aspect-square overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition hover:scale-[1.02]"
          >
            <img :src="item.image" :alt="item.alt" class="h-full w-full object-cover" />
          </NuxtLink>
        </div>

        <p v-else class="mt-6 text-center text-sm text-primary-350">هنوز کادویی به ویش لیست اضافه نشده.</p>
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

    <BottomNav />
  </div>
</template>
