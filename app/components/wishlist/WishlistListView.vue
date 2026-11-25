<script lang="ts" setup>
import IconBell from '~icons/mdi/bell-outline';
import IconDots from '~icons/mdi/dots-horizontal';
import IconChevronRight from '~icons/mdi/chevron-right';
import type { WishlistEntry, WishlistOwner } from '~~/shared/types';

const props = defineProps<{
  owner: WishlistOwner;
  title: string;
  items: WishlistEntry[];
  /** true = لیست خودم (بدون وضعیت رزرو) */
  isOwner: boolean;
}>();
const emit = defineEmits<{ (e: 'back'): void }>();

const { unreadCount } = useNotifications();

const base = computed(() =>
  props.isOwner ? '/profile/wishlist' : `/users/${props.owner.id}/wishlist`
);

const iconBtn =
  'flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90 hover:bg-box-tertiary';
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-secondary"
  >
    <div class="mx-auto w-full max-w-5xl px-4 sm:px-6 lg:px-8 pb-32 pt-6">
      <!-- RTL: اولین فرزند سمت راست است -->
      <div class="flex items-center justify-between">
        <button
          type="button"
          :class="iconBtn"
          aria-label="بازگشت"
          @click="emit('back')"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>
        <div class="flex items-center gap-2">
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
          <button type="button" :class="iconBtn" aria-label="بیشتر">
            <IconDots class="h-5 w-5" />
          </button>
        </div>
      </div>

      <header class="mt-6 flex flex-col items-center text-center">
        <img
          :src="owner.avatar"
          alt=""
          class="h-14 w-14 sm:h-16 sm:w-16 rounded-full border-2 border-box-300 bg-box-secondary object-cover shadow-sm"
        />
        <h1 class="mt-3 text-lg sm:text-xl font-bold text-primary-700">{{ title }}</h1>
        <p class="mt-1 text-xs sm:text-sm text-primary-400">
          <span dir="ltr" class="inline-block font-medium">{{ owner.username }}</span>
          · {{ items.length.toLocaleString('fa-IR') }} آیتم
        </p>
      </header>

      <ul
        v-if="items.length"
        class="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-4 md:grid-cols-4 lg:grid-cols-4 xl:grid-cols-5"
      >
        <li v-for="item in items" :key="item.id">
          <NuxtLink :to="`${base}/${item.id}`" class="group block">
            <div
              class="relative aspect-[3/4] overflow-hidden rounded-2xl bg-box-secondary shadow-sm transition duration-200 group-hover:scale-[1.02] group-hover:shadow-md"
            >
              <img
                :src="item.image"
                :alt="item.title"
                class="h-full w-full object-cover"
              />
              <!-- فقط برای بازدیدکننده‌ها -->
              <span
                v-if="!isOwner && item.reservedBy?.length"
                class="absolute left-1/2 top-3 -translate-x-1/2 rounded-full bg-black/55 px-3 py-1 text-xs text-white backdrop-blur-md"
              >
                رزرو شده
              </span>
            </div>
            <div class="mt-2.5 flex items-center justify-between gap-2 px-1">
              <p class="truncate text-sm font-semibold text-primary-700 group-hover:text-accent-500">
                {{ item.title }}
              </p>
              <p class="flex-shrink-0 text-xs text-primary-400">
                {{ formatPrice(item.price) }} <span class="text-[10px] text-primary-350">تومان</span>
              </p>
            </div>
          </NuxtLink>
        </li>
      </ul>
      <p v-else class="mt-16 text-center text-sm text-primary-350">
        هنوز کادویی اضافه نشده.
      </p>
    </div>

    <BottomNav />
  </div>
</template>
