<script lang="ts" setup>
import IconCog from '~icons/mdi/cog-outline';
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconPencil from '~icons/mdi/pencil-outline';
import IconChevronLeft from '~icons/mdi/chevron-left';
import IconChevronRight from '~icons/mdi/chevron-right';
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
}>();

const emit = defineEmits<{
  (e: 'edit'): void;
  (e: 'toggle-follow'): void;
  (e: 'back'): void;
}>();

const { unreadCount } = useNotifications();

const fa = (n: number) => n.toLocaleString('fa-IR');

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
          <button v-if="isOwner" type="button" :class="iconBtn" aria-label="تنظیمات">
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
        <h1 class="mt-3 text-xl sm:text-2xl font-bold text-primary-700">{{ user.name }}</h1>
        <p class="text-sm sm:text-base text-primary-400" dir="ltr">{{ user.username }}</p>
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
          <span><b class="font-semibold text-primary-500">{{ fa(user.followers) }}</b> دنبال کننده</span>
          <span class="h-1 w-1 rounded-full bg-primary-500" />
          <span><b class="font-semibold text-primary-500">{{ fa(user.following) }}</b> دنبال شونده</span>
        </div>

        <button
          v-if="isOwner"
          type="button"
          class="mt-5 flex w-full max-w-xs sm:max-w-sm items-center justify-center gap-1.5 rounded-full border border-box-300 bg-box-primary py-2.5 sm:py-3 text-sm font-medium text-primary-500 transition-all duration-200 hover:bg-box-secondary hover:shadow-sm active:scale-95"
          @click="emit('edit')"
        >
          <IconPencil class="h-4 w-4" />
          ویرایش پروفایل
        </button>

        <button
          v-else
          type="button"
          class="mt-5 w-full max-w-xs sm:max-w-sm rounded-full py-2.5 sm:py-3 text-sm font-medium transition-all duration-200 active:scale-95 shadow-sm"
          :class="
            user.isFollowing
              ? 'border border-box-300 bg-box-primary text-primary-500'
              : 'bg-black text-white hover:bg-neutral-800'
          "
          :aria-pressed="!!user.isFollowing"
          @click="emit('toggle-follow')"
        >
          {{ user.isFollowing ? 'دنبال می‌کنید' : 'دنبال کردن' }}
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

    <BottomNav />
  </div>
</template>
