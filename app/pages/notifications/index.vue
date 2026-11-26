<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCheckAll from '~icons/mdi/check-all';
import IconTrash from '~icons/mdi/trash-can-outline';
import IconCalendar from '~icons/mdi/calendar-blank-outline';
import IconGift from '~icons/mdi/gift-outline';
import IconAccountPlus from '~icons/mdi/account-plus-outline';
import IconBell from '~icons/mdi/bell-outline';
import IconSparkles from '~icons/mdi/creation-outline';
import IconClose from '~icons/mdi/close';
import type { NotificationItem, NotificationType } from '~~/shared/types';

const goBack = useGoBack('/');
const {
  notifications,
  unreadCount,
  markAsRead,
  markAllAsRead,
  removeNotification,
  clearAll,
  toggleFollow,
} = useNotifications();

// Hydrate from server API
const config = useRuntimeConfig();
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: initialNotifications } = await useFetch<NotificationItem[]>(
  `${config.public.apiBase}/api/v1/notifications`,
  { credentials: 'include', headers }
);
if (initialNotifications.value && notifications.value.length === 0) {
  notifications.value = initialNotifications.value;
}

// فیلتر تب‌ها
type FilterTab = 'all' | 'event' | 'gift' | 'follow';
const activeTab = ref<FilterTab>('all');

const tabs = [
  { key: 'all' as FilterTab, label: 'همه' },
  { key: 'event' as FilterTab, label: 'مناسبت‌ها 🎂' },
  { key: 'gift' as FilterTab, label: 'کادوها 🎁' },
  { key: 'follow' as FilterTab, label: 'دوستان 👥' },
];

const filteredNotifications = computed(() => {
  if (activeTab.value === 'all') return notifications.value;
  return notifications.value.filter((n) => n.type === activeTab.value);
});

// دسته‌بندی اعلان‌ها به «جدید» و «پیشین»
const newNotifications = computed(() =>
  filteredNotifications.value.filter((n) => !n.isRead)
);

const earlierNotifications = computed(() =>
  filteredNotifications.value.filter((n) => n.isRead)
);

function handleNotificationClick(item: NotificationItem) {
  void markAsRead(item.id);
  if (item.targetUrl) {
    navigateTo(item.targetUrl);
  }
}

function handleFollowClick(e: Event, userId: string) {
  e.stopPropagation();
  toggleFollow(userId);
}

function handleDeleteClick(e: Event, id: string) {
  e.stopPropagation();
  void removeNotification(id);
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-32 pt-6">
    <div class="mx-auto w-full max-w-2xl px-4 sm:px-6">
      <!-- هدر صفحه -->
      <header class="flex items-center justify-between pb-3">
        <div class="flex items-center gap-3">
          <button
            type="button"
            class="flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90 hover:bg-box-tertiary"
            aria-label="بازگشت"
            @click="goBack"
          >
            <IconChevronRight class="h-5 w-5" />
          </button>

          <div>
            <h1 class="flex items-center gap-2 text-lg sm:text-xl font-bold text-primary-700">
              اعلان‌ها
              <span
                v-if="unreadCount > 0"
                class="flex h-5 min-w-5 items-center justify-center rounded-full bg-accent-500 px-1.5 text-xs font-bold text-white shadow-sm"
              >
                {{ unreadCount }}
              </span>
            </h1>
          </div>
        </div>

        <div class="flex items-center gap-2">
          <!-- دکمه خوانده شدن همه -->
          <button
            v-if="unreadCount > 0"
            type="button"
            class="flex items-center gap-1.5 rounded-full border border-box-300 bg-box-primary px-3 py-1.5 text-xs font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95 shadow-sm"
            @click="markAllAsRead"
          >
            <IconCheckAll class="h-4 w-4 text-accent-500" />
            <span>خواندن همه</span>
          </button>

          <!-- دکمه پاک کردن همه -->
          <button
            v-if="notifications.length > 0"
            type="button"
            class="flex h-9 w-9 items-center justify-center rounded-full text-primary-400 transition hover:bg-box-secondary hover:text-red-500 active:scale-90"
            title="پاک کردن همه اعلان‌ها"
            @click="clearAll"
          >
            <IconTrash class="h-4 w-4" />
          </button>
        </div>
      </header>

      <!-- تب‌های فیلتر (مثل اینستاگرام) -->
      <div class="mt-4 flex gap-2 overflow-x-auto pb-2 [&::-webkit-scrollbar]:hidden" style="scrollbar-width: none">
        <button
          v-for="t in tabs"
          :key="t.key"
          type="button"
          class="flex-shrink-0 rounded-full px-4 py-2 text-xs sm:text-sm font-medium transition-all duration-200 active:scale-95 shadow-sm"
          :class="
            activeTab === t.key
              ? 'bg-primary-700 text-white dark:bg-accent-500 font-semibold'
              : 'border border-box-300 bg-box-primary text-primary-400 hover:bg-box-secondary'
          "
          @click="activeTab = t.key"
        >
          {{ t.label }}
        </button>
      </div>

      <!-- لیست اعلان‌ها -->
      <div v-if="filteredNotifications.length" class="mt-6 flex flex-col gap-6">
        <!-- بخش اعلان‌های جدید / خوانده نشده -->
        <section v-if="newNotifications.length">
          <h2 class="mb-3 text-xs sm:text-sm font-bold text-accent-500">
            جدید ({{ newNotifications.length }})
          </h2>

          <div class="flex flex-col gap-2.5">
            <div
              v-for="item in newNotifications"
              :key="item.id"
              class="group relative flex cursor-pointer items-center justify-between gap-3 rounded-2xl border border-accent-300/40 bg-box-primary p-3.5 shadow-sm transition-all hover:bg-box-secondary/80 hover:shadow-md"
              @click="handleNotificationClick(item)"
            >
              <!-- آیکون نوع اعلان یا آواتار کاربر -->
              <div class="relative flex-shrink-0">
                <img
                  v-if="item.user?.avatar"
                  :src="item.user.avatar"
                  alt=""
                  class="h-12 w-12 rounded-full border border-box-300 bg-box-secondary object-cover"
                />
                <div
                  v-else
                  class="flex h-12 w-12 items-center justify-center rounded-2xl bg-accent-100 text-accent-500 dark:bg-accent-950"
                >
                  <IconCalendar v-if="item.type === 'event'" class="h-6 w-6" />
                  <IconGift v-else-if="item.type === 'gift'" class="h-6 w-6" />
                  <IconSparkles v-else class="h-6 w-6" />
                </div>

                <!-- نشان کوچک روی تصویر -->
                <span
                  class="absolute -bottom-1 -left-1 flex h-5 w-5 items-center justify-center rounded-full text-white shadow-sm"
                  :class="{
                    'bg-accent-500': item.type === 'event',
                    'bg-purple-600': item.type === 'gift',
                    'bg-blue-600': item.type === 'follow',
                    'bg-emerald-600': item.type === 'system',
                  }"
                >
                  <IconCalendar v-if="item.type === 'event'" class="h-3 w-3" />
                  <IconGift v-else-if="item.type === 'gift'" class="h-3 w-3" />
                  <IconAccountPlus v-else-if="item.type === 'follow'" class="h-3 w-3" />
                  <IconSparkles v-else class="h-3 w-3" />
                </span>
              </div>

              <!-- متن اعلان -->
              <div class="min-w-0 flex-1">
                <div class="flex items-center gap-2">
                  <p class="truncate text-sm font-bold text-primary-700">
                    {{ item.title }}
                  </p>
                  <!-- نقطه نشانگر خوانده نشده -->
                  <span class="h-2 w-2 flex-shrink-0 rounded-full bg-accent-500"></span>
                </div>
                <p class="mt-1 line-clamp-2 text-xs sm:text-sm text-primary-500 leading-5">
                  {{ item.message }}
                </p>
                <div class="mt-1.5 flex items-center gap-2 text-[11px] text-primary-350">
                  <span>{{ item.time }}</span>
                  <span v-if="item.eventDate" class="rounded bg-box-secondary px-1.5 py-0.5 text-primary-400">
                    {{ item.eventDate }}
                  </span>
                </div>
              </div>

              <!-- اکشن سمت چپ (دکمه فالو، تصویر کادو، یا دکمه حذف) -->
              <div class="flex flex-shrink-0 items-center gap-2">
                <!-- دکمه فالو بک -->
                <button
                  v-if="item.type === 'follow' && item.user"
                  type="button"
                  class="rounded-full px-3.5 py-1.5 text-xs font-semibold transition active:scale-95 shadow-sm"
                  :class="
                    item.user.isFollowing
                      ? 'border border-box-300 bg-box-secondary text-primary-500'
                      : 'bg-black text-white hover:bg-neutral-800'
                  "
                  @click="handleFollowClick($event, item.user.id)"
                >
                  {{ item.user.isFollowing ? 'دنبال می‌کنید' : 'دنبال کردن' }}
                </button>

                <!-- پیش‌نمایش تصویر کادو -->
                <div
                  v-else-if="item.gift?.image"
                  class="h-11 w-11 overflow-hidden rounded-xl bg-box-secondary shadow-sm"
                >
                  <img
                    :src="item.gift.image"
                    :alt="item.gift.title"
                    class="h-full w-full object-cover"
                  />
                </div>

                <!-- دکمه حذف اعلان -->
                <button
                  type="button"
                  class="flex h-7 w-7 items-center justify-center rounded-full text-primary-350 opacity-0 transition group-hover:opacity-100 hover:bg-box-secondary hover:text-red-500"
                  aria-label="حذف"
                  @click="handleDeleteClick($event, item.id)"
                >
                  <IconClose class="h-4 w-4" />
                </button>
              </div>
            </div>
          </div>
        </section>

        <!-- بخش اعلان‌های قبلی -->
        <section v-if="earlierNotifications.length">
          <h2 class="mb-3 text-xs sm:text-sm font-semibold text-primary-400">
            قبلی
          </h2>

          <div class="flex flex-col gap-2">
            <div
              v-for="item in earlierNotifications"
              :key="item.id"
              class="group relative flex cursor-pointer items-center justify-between gap-3 rounded-2xl border border-box-300/60 bg-box-primary/70 p-3.5 transition-all hover:bg-box-primary hover:shadow-sm"
              @click="handleNotificationClick(item)"
            >
              <!-- آیکون یا آواتار -->
              <div class="relative flex-shrink-0">
                <img
                  v-if="item.user?.avatar"
                  :src="item.user.avatar"
                  alt=""
                  class="h-11 w-11 rounded-full border border-box-300 bg-box-secondary object-cover opacity-90"
                />
                <div
                  v-else
                  class="flex h-11 w-11 items-center justify-center rounded-2xl bg-box-secondary text-primary-400"
                >
                  <IconCalendar v-if="item.type === 'event'" class="h-5 w-5" />
                  <IconGift v-else-if="item.type === 'gift'" class="h-5 w-5" />
                  <IconSparkles v-else class="h-5 w-5" />
                </div>
              </div>

              <!-- متن اعلان -->
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-600">
                  {{ item.title }}
                </p>
                <p class="mt-0.5 line-clamp-2 text-xs text-primary-400 leading-5">
                  {{ item.message }}
                </p>
                <p class="mt-1 text-[11px] text-primary-350">
                  {{ item.time }}
                </p>
              </div>

              <!-- تصویر یا دکمه -->
              <div class="flex flex-shrink-0 items-center gap-2">
                <div
                  v-if="item.gift?.image"
                  class="h-10 w-10 overflow-hidden rounded-xl bg-box-secondary opacity-80"
                >
                  <img
                    :src="item.gift.image"
                    :alt="item.gift.title"
                    class="h-full w-full object-cover"
                  />
                </div>

                <button
                  type="button"
                  class="flex h-7 w-7 items-center justify-center rounded-full text-primary-350 opacity-0 transition group-hover:opacity-100 hover:bg-box-secondary hover:text-red-500"
                  aria-label="حذف"
                  @click="handleDeleteClick($event, item.id)"
                >
                  <IconClose class="h-4 w-4" />
                </button>
              </div>
            </div>
          </div>
        </section>
      </div>

      <!-- وضعیت خالی بودن اعلان‌ها -->
      <div
        v-else
        class="mt-16 flex flex-col items-center rounded-3xl border border-box-300 bg-box-primary p-12 text-center shadow-sm"
      >
        <div class="flex h-16 w-16 items-center justify-center rounded-full bg-accent-100 text-accent-500 dark:bg-accent-950">
          <IconBell class="h-8 w-8" />
        </div>
        <h3 class="mt-4 text-base font-bold text-primary-700">اعلانی وجود ندارد</h3>
        <p class="mt-1 text-xs text-primary-400 max-w-xs">
          در حال حاضر هیچ اعلان جدیدی در این دسته‌بندی ثبت نشده است.
        </p>
        <button
          type="button"
          class="mt-6 rounded-full bg-accent-500 px-6 py-2 text-sm font-semibold text-white transition hover:bg-accent-600 active:scale-95 shadow-sm"
          @click="activeTab = 'all'"
        >
          مشاهده همه اعلان‌ها
        </button>
      </div>
    </div>

    <BottomNav />
  </div>
</template>
