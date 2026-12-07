<script lang="ts" setup>
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconCalendar from '~icons/mdi/calendar-blank-outline';
import IconPlus from '~icons/mdi/plus';

const route = useRoute();
const auth = useAuth();

const isAddModalOpen = ref(false);

const myAvatar = computed(() => auth.user.value?.avatar || '/images/NOT-TO-SAY.webp');

// ترتیب در RTL از راست به چپ: پروفایل، مخاطبین، تقویم (مثل طرح)
// match: مسیرهایی که این تب را فعال نگه می‌دارند
const tabs = [
  {
    key: 'profile',
    path: '/',
    label: 'پروفایل',
    icon: null,
    // '/' فقط با تطابق دقیق فعال می‌شود (نه همه مسیرها)؛ /profile/* هم زیرمجموعه پروفایل است
    match: ['/', '/profile'],
  },
  // پروفایل دیگران (/users/:id) هم زیرمجموعه مخاطبین است
  {
    key: 'contacts',
    path: '/contacts',
    label: 'مخاطبین',
    icon: IconAccountGroup,
    match: ['/contacts', '/users'],
  },
  {
    key: 'calendar',
    path: '/calendar',
    label: 'تقویم',
    icon: IconCalendar,
    match: ['/calendar'],
  },
];

function isActive(match: string[]) {
  return match.some((p) =>
    p === '/'
      ? route.path === '/'
      : route.path === p || route.path.startsWith(`${p}/`)
  );
}
</script>

<template>
  <template v-if="auth.isAuthenticated.value">
    <nav
      class="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex items-center justify-center gap-3 px-4"
      style="padding-bottom: calc(env(safe-area-inset-bottom, 0px) + 1rem)"
    >
      <!-- Quick add: دایره شناور اضافه کردن -->
      <button
        type="button"
        class="pointer-events-auto flex h-14 w-14 flex-shrink-0 items-center justify-center rounded-full bg-accent-500 text-white shadow-[0_8px_30px_rgba(251,89,69,0.35)] transition duration-200 hover:scale-105 active:scale-90"
        aria-label="افزودن کادو به لیست کادو"
        title="افزودن کادو به لیست کادو"
        @click="isAddModalOpen = true"
      >
        <IconPlus class="h-6 w-6 stroke-2" />
      </button>

      <!-- Tabs capsule -->
      <div
        class="pointer-events-auto flex h-14 items-center gap-1 rounded-full border border-box-300 bg-box-primary/95 px-2.5 shadow-[0_8px_30px_rgba(0,0,0,0.12)] backdrop-blur-md"
      >
        <NuxtLink
          v-for="tab in tabs"
          :key="tab.key"
          :to="tab.path"
          :aria-label="tab.label"
          :aria-current="isActive(tab.match) ? 'page' : undefined"
          class="flex h-12 w-12 sm:w-14 items-center justify-center rounded-full transition-transform duration-200 active:scale-95"
        >
          <span
            class="flex h-10 w-10 sm:w-12 items-center justify-center rounded-full transition-colors duration-200"
            :class="
              isActive(tab.match)
                ? 'bg-box-secondary text-accent-500'
                : 'text-primary-350 hover:text-primary-500'
            "
          >
            <img
              v-if="tab.key === 'profile'"
              :src="myAvatar"
              alt=""
              class="h-7 w-7 rounded-full border border-box-300 bg-box-secondary object-cover"
            />
            <component :is="tab.icon" v-else class="h-6 w-6" />
          </span>
        </NuxtLink>
      </div>
    </nav>

    <AddWishlistItemModal v-if="isAddModalOpen" @close="isAddModalOpen = false" />
  </template>
</template>
