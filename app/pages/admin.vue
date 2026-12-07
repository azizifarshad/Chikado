<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import IconSearch from '~icons/mdi/magnify';
import IconClose from '~icons/mdi/close';
import IconRefresh from '~icons/mdi/refresh';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconShield from '~icons/mdi/shield-account-outline';
import AdminUserRelationsModal from '~/components/admin/AdminUserRelationsModal.vue';
import type { AdminUserSummary } from '~~/shared/types';
import { faNum, formatIranPhoneForDisplay } from '~/utils/format';
import { formatJFull, isoToJ } from '~/utils/jalali';
import { toEnglishDigits } from '~/utils/username';

const auth = useAuth();
const goBack = useGoBack('/');
const { getUsers } = useAdmin();

if (!auth.isAdmin.value) {
  await navigateTo('/', { replace: true });
}

const {
  data: initialUsers,
  status,
  error: fetchError,
} = await useApiFetch<AdminUserSummary[]>('/api/v1/admin/users', {
  immediate: auth.isAdmin.value,
});

const users = ref<AdminUserSummary[]>((initialUsers.value as AdminUserSummary[] | null) ?? []);
watch(initialUsers, (val) => {
  if (Array.isArray(val)) {
    users.value = val as AdminUserSummary[];
  }
});

const refreshing = ref(false);
const loadError = ref('');
const searchQuery = ref('');
const selectedUser = ref<AdminUserSummary | null>(null);
const relationsModalOpen = ref(false);

async function refreshUsers() {
  if (!auth.isAdmin.value || refreshing.value) return;
  refreshing.value = true;
  loadError.value = '';
  try {
    users.value = await getUsers();
  } catch {
    loadError.value = 'خطا در دریافت لیست کاربران.';
  } finally {
    refreshing.value = false;
  }
}

onMounted(() => {
  if (!auth.isAdmin.value) {
    void navigateTo('/', { replace: true });
    return;
  }
  void refreshUsers();
});

const filteredUsers = computed(() => {
  const q = toEnglishDigits(searchQuery.value).trim().toLowerCase().replace(/^@/, '');
  if (!q) return users.value;

  return users.value.filter((u) => {
    const displayPhone = formatIranPhoneForDisplay(u.phoneNumber).toLowerCase();
    return (
      u.username.toLowerCase().includes(q) ||
      u.name.toLowerCase().includes(q) ||
      u.phoneNumber.toLowerCase().includes(q) ||
      displayPhone.includes(q)
    );
  });
});

function formatBirthDate(isoDate: string): string {
  const j = isoToJ(isoDate);
  return j ? formatJFull(j) : isoDate || '—';
}

function openRelationsModal(user: AdminUserSummary) {
  selectedUser.value = user;
  relationsModalOpen.value = true;
}

function closeRelationsModal() {
  relationsModalOpen.value = false;
}
</script>

<template>
  <div
    v-if="auth.isAdmin.value"
    dir="rtl"
    class="mx-auto w-full max-w-6xl px-4 py-6 pb-28 sm:px-6 lg:px-8"
  >
    <!-- Header card -->
    <div class="rounded-3xl border border-box-300 bg-box-primary p-5 shadow-sm sm:p-6">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div class="flex items-center gap-3">
          <button
            type="button"
            class="flex h-9 w-9 cursor-pointer items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90"
            aria-label="بازگشت"
            @click="goBack"
          >
            <IconChevronRight class="h-5 w-5" />
          </button>

          <div>
            <div class="flex items-center gap-2">
              <IconShield class="h-5 w-5 text-accent-500" />
              <h1 class="text-lg font-extrabold text-primary-700 sm:text-xl">مدیریت کاربران</h1>
              <span
                class="rounded-full bg-box-secondary px-2.5 py-0.5 text-xs font-semibold text-primary-500 border border-box-300"
              >
                {{ faNum(users.length) }} کاربر
              </span>
            </div>
            <p class="mt-0.5 text-xs text-primary-400">
              مشاهده فهرست کاربران، مخاطبین و ارتباطات دنبال‌کنندگی
            </p>
          </div>
        </div>

        <button
          type="button"
          :disabled="refreshing"
          class="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary px-3.5 py-2 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
          @click="refreshUsers"
        >
          <IconRefresh class="h-4 w-4" :class="refreshing ? 'animate-spin' : ''" />
          <span>به‌روزرسانی</span>
        </button>
      </div>

      <!-- Search -->
      <div class="relative mt-4">
        <IconSearch class="pointer-events-none absolute right-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-primary-350" />
        <input
          v-model="searchQuery"
          type="text"
          placeholder="جستجو با نام کاربری، اسم نمایشی یا شماره موبایل..."
          class="w-full rounded-2xl border border-box-300 bg-box-secondary py-2.5 pr-10 pl-9 text-sm text-primary-700 placeholder-primary-350 outline-none transition focus:border-accent-500"
        />
        <button
          v-if="searchQuery"
          type="button"
          class="absolute left-3 top-1/2 -translate-y-1/2 cursor-pointer text-primary-400 hover:text-primary-600"
          aria-label="پاک کردن جستجو"
          @click="searchQuery = ''"
        >
          <IconClose class="h-4 w-4" />
        </button>
      </div>
    </div>

    <!-- Loading / Error / Empty -->
    <div v-if="status === 'pending' && users.length === 0" class="flex justify-center py-16">
      <div class="h-10 w-10 animate-spin rounded-full border-4 border-box-300 border-t-accent-500" />
    </div>

    <div
      v-else-if="(fetchError || loadError) && users.length === 0"
      class="mt-5 rounded-3xl border border-box-300 bg-box-primary p-8 text-center shadow-sm"
    >
      <p class="text-sm font-semibold text-red-500">
        {{ loadError || 'خطا در دریافت فهرست کاربران.' }}
      </p>
      <button
        type="button"
        class="mt-4 cursor-pointer rounded-full bg-accent-500 px-5 py-2 text-xs font-semibold text-white transition active:scale-95"
        @click="refreshUsers"
      >
        تلاش مجدد
      </button>
    </div>

    <div
      v-else-if="filteredUsers.length === 0"
      class="mt-5 rounded-3xl border border-box-300 bg-box-primary p-10 text-center text-sm text-primary-400 shadow-sm"
    >
      {{ searchQuery.trim() ? 'کاربری با این مشخصات پیدا نشد.' : 'هنوز کاربری ثبت‌نام نکرده است.' }}
    </div>

    <template v-else>
      <!-- Desktop Table -->
      <div class="mt-5 hidden overflow-hidden rounded-3xl border border-box-300 bg-box-primary shadow-sm md:block">
        <div class="overflow-x-auto">
          <table class="w-full text-right text-sm">
            <thead class="border-b border-box-300 bg-box-secondary/80 text-xs font-semibold text-primary-500">
              <tr>
                <th class="px-5 py-3.5">اسم نمایشی</th>
                <th class="px-4 py-3.5">نام کاربری</th>
                <th class="px-4 py-3.5">شماره موبایل</th>
                <th class="px-4 py-3.5">تاریخ تولد</th>
                <th class="px-5 py-3.5 text-left">مخاطبین و دنبال‌کننده‌ها</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-box-300">
              <tr
                v-for="u in filteredUsers"
                :key="u.id"
                class="transition-colors hover:bg-box-secondary/45"
              >
                <td class="px-5 py-3.5">
                  <div class="flex items-center gap-3">
                    <img
                      :src="u.avatar"
                      :alt="u.name"
                      class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 object-cover"
                    />
                    <div class="min-w-0">
                      <div class="flex flex-wrap items-center gap-1.5">
                        <span class="font-semibold text-primary-700">{{ u.name }}</span>
                        <span
                          v-if="u.role === 'Admin'"
                          class="rounded-full bg-accent-500/15 px-2 py-0.5 text-[10px] font-bold text-accent-500"
                        >
                          مدیر
                        </span>
                        <span
                          v-if="!u.isPhoneVerified"
                          class="rounded-full bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-400 border border-box-300"
                        >
                          تایید نشده
                        </span>
                      </div>
                    </div>
                  </div>
                </td>

                <td class="px-4 py-3.5">
                  <span dir="ltr" class="inline-block font-mono text-xs text-primary-500">
                    @{{ u.username }}
                  </span>
                </td>

                <td class="px-4 py-3.5">
                  <span dir="ltr" class="inline-block font-mono text-xs text-primary-600">
                    {{ formatIranPhoneForDisplay(u.phoneNumber) }}
                  </span>
                </td>

                <td class="px-4 py-3.5 text-xs text-primary-600">
                  {{ formatBirthDate(u.birthDate) }}
                </td>

                <td class="px-5 py-3.5 text-left">
                  <button
                    type="button"
                    class="inline-flex cursor-pointer items-center gap-1.5 rounded-full bg-accent-500 px-3.5 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
                    @click="openRelationsModal(u)"
                  >
                    <IconAccountGroup class="h-4 w-4" />
                    <span>مخاطبین</span>
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Mobile Cards -->
      <div class="mt-4 flex flex-col gap-3 md:hidden">
        <div
          v-for="u in filteredUsers"
          :key="u.id"
          class="rounded-3xl border border-box-300 bg-box-primary p-4 shadow-sm"
        >
          <div class="flex items-center justify-between gap-3">
            <div class="flex min-w-0 items-center gap-3">
              <img
                :src="u.avatar"
                :alt="u.name"
                class="h-11 w-11 flex-shrink-0 rounded-full border border-box-300 object-cover"
              />
              <div class="min-w-0">
                <div class="flex flex-wrap items-center gap-1.5">
                  <span class="truncate text-sm font-bold text-primary-700">{{ u.name }}</span>
                  <span
                    v-if="u.role === 'Admin'"
                    class="rounded-full bg-accent-500/15 px-2 py-0.5 text-[10px] font-bold text-accent-500"
                  >
                    مدیر
                  </span>
                  <span
                    v-if="!u.isPhoneVerified"
                    class="rounded-full bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-400 border border-box-300"
                  >
                    تایید نشده
                  </span>
                </div>
                <span dir="ltr" class="mt-0.5 inline-block font-mono text-xs text-primary-400">
                  @{{ u.username }}
                </span>
              </div>
            </div>

            <button
              type="button"
              class="inline-flex flex-shrink-0 cursor-pointer items-center gap-1.5 rounded-full bg-accent-500 px-3.5 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
              @click="openRelationsModal(u)"
            >
              <IconAccountGroup class="h-4 w-4" />
              <span>مخاطبین</span>
            </button>
          </div>

          <div class="mt-3 grid grid-cols-2 gap-2 rounded-2xl bg-box-secondary px-3 py-2.5 text-xs">
            <div>
              <span class="block text-[11px] text-primary-400">شماره موبایل</span>
              <span dir="ltr" class="mt-0.5 inline-block font-mono font-medium text-primary-700">
                {{ formatIranPhoneForDisplay(u.phoneNumber) }}
              </span>
            </div>
            <div>
              <span class="block text-[11px] text-primary-400">تاریخ تولد</span>
              <span class="mt-0.5 block font-medium text-primary-700">
                {{ formatBirthDate(u.birthDate) }}
              </span>
            </div>
          </div>
        </div>
      </div>
    </template>

    <AdminUserRelationsModal
      :open="relationsModalOpen"
      :user="selectedUser"
      @close="closeRelationsModal"
    />
  </div>
</template>
