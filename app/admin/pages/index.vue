<script lang="ts" setup>
import IconSearch from '~icons/mdi/magnify';
import IconClose from '~icons/mdi/close';
import IconRefresh from '~icons/mdi/refresh';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconPencil from '~icons/mdi/pencil-outline';
import IconTrash from '~icons/mdi/delete-outline';
import IconShield from '~icons/mdi/shield-account-outline';
import IconFeedback from '~icons/mdi/message-text-outline';
import AdminUserRelationsModal from '~/components/admin/AdminUserRelationsModal.vue';
import AdminEditUserModal from '~/components/admin/AdminEditUserModal.vue';
import FeedbackList from '~/components/feedback/FeedbackList.vue';
import type { AdminUserSummary, FeedbackItem, UserGender } from '~~/shared/types';
import { faNum, formatIranPhoneForDisplay } from '~/utils/format';
import { extractApiErrorMessage } from '~/utils/imageEditor';
import { formatJFull, isoToJ } from '~/utils/jalali';
import { toEnglishDigits } from '~/utils/username';

type AdminSectionTab = 'users' | 'feedback';
type UserFilter = 'all' | 'admins' | 'unverified';
type FeedbackFilter = 'all' | 'unreplied' | 'replied';

definePageMeta({
  layout: 'admin',
});

const auth = useAuth();
const route = useRoute();
const router = useRouter();
const notify = useNotify();
const { getUsers, deleteUser } = useAdmin();
const {
  getFeedbacks: getAdminFeedbacks,
  replyToFeedback: replyToAdminFeedback,
  deleteFeedback: deleteAdminFeedback,
} = useFeedback({ adminScope: true });

if (!auth.isAdmin.value) {
  await navigateTo('/login', { replace: true });
}

const activeSection = computed<AdminSectionTab>({
  get: () => (route.query.tab === 'feedback' ? 'feedback' : 'users'),
  set: (tab) => {
    void router.replace({
      query: tab === 'feedback' ? { ...route.query, tab: 'feedback' } : { ...route.query, tab: undefined },
    });
  },
});

const {
  data: initialUsers,
  status,
  error: fetchError,
} = await useApiFetch<AdminUserSummary[]>('/api/v1/admin/users', {
  immediate: auth.isAdmin.value,
});

const {
  data: initialFeedbacks,
  status: feedbackStatus,
} = await useApiFetch<FeedbackItem[]>('/api/v1/admin/feedback', {
  immediate: auth.isAdmin.value,
});

const users = ref<AdminUserSummary[]>((initialUsers.value as AdminUserSummary[] | null) ?? []);
watch(initialUsers, (val) => {
  if (Array.isArray(val)) {
    users.value = val as AdminUserSummary[];
  }
});

const feedbacks = ref<FeedbackItem[]>((initialFeedbacks.value as FeedbackItem[] | null) ?? []);
watch(initialFeedbacks, (val) => {
  if (Array.isArray(val)) {
    feedbacks.value = val as FeedbackItem[];
  }
});

const refreshing = ref(false);
const loadError = ref('');
const searchQuery = ref('');
const activeFilter = ref<UserFilter>('all');

const feedbackRefreshing = ref(false);
const feedbackLoadError = ref('');
const feedbackSearchQuery = ref('');
const feedbackFilter = ref<FeedbackFilter>('all');
const feedbackReplyBusyId = ref<string | null>(null);
const feedbackDeleteBusyId = ref<string | null>(null);
const deletingFeedback = ref<FeedbackItem | null>(null);

const relationsUser = ref<AdminUserSummary | null>(null);
const relationsModalOpen = ref(false);

const editingUser = ref<AdminUserSummary | null>(null);
const editModalOpen = ref(false);

const deletingUser = ref<AdminUserSummary | null>(null);
const deleteDialogOpen = ref(false);
const deletingBusy = ref(false);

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

async function refreshFeedbacks() {
  if (!auth.isAdmin.value || feedbackRefreshing.value) return;
  feedbackRefreshing.value = true;
  feedbackLoadError.value = '';
  try {
    feedbacks.value = await getAdminFeedbacks();
  } catch {
    feedbackLoadError.value = 'خطا در دریافت لیست بازخوردها.';
  } finally {
    feedbackRefreshing.value = false;
  }
}

onMounted(() => {
  if (!auth.isAdmin.value) {
    void navigateTo('/login', { replace: true });
    return;
  }
  void refreshUsers();
  void refreshFeedbacks();
});

const feedbackStats = computed(() => {
  const total = feedbacks.value.length;
  const replied = feedbacks.value.filter((f) => f.replies.length > 0).length;
  const unreplied = total - replied;
  return { total, replied, unreplied };
});

const feedbackFilterTabs = computed(() => [
  { key: 'all' as const, label: 'همه بازخوردها', count: feedbackStats.value.total },
  { key: 'unreplied' as const, label: 'در انتظار پاسخ', count: feedbackStats.value.unreplied },
  { key: 'replied' as const, label: 'پاسخ داده شده', count: feedbackStats.value.replied },
]);

const filteredFeedbacks = computed(() => {
  const q = feedbackSearchQuery.value.trim().toLowerCase().replace(/^@/, '');
  return feedbacks.value.filter((f) => {
    if (feedbackFilter.value === 'unreplied' && f.replies.length > 0) return false;
    if (feedbackFilter.value === 'replied' && f.replies.length === 0) return false;
    if (!q) return true;
    return (
      f.message.toLowerCase().includes(q) ||
      f.author.name.toLowerCase().includes(q) ||
      f.author.username.toLowerCase().includes(q)
    );
  });
});

async function handleAdminReplyFeedback(feedbackId: string, replyText: string) {
  if (feedbackReplyBusyId.value) return;
  feedbackReplyBusyId.value = feedbackId;
  try {
    const updated = await replyToAdminFeedback(feedbackId, { message: replyText });
    feedbacks.value = feedbacks.value.map((item) => (item.id === feedbackId ? updated : item));
    notify.success('پاسخ برای کاربر ثبت شد');
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'ثبت پاسخ انجام نشد.'));
  } finally {
    feedbackReplyBusyId.value = null;
  }
}

async function confirmDeleteFeedback() {
  const target = deletingFeedback.value;
  if (!target || feedbackDeleteBusyId.value) return;
  feedbackDeleteBusyId.value = target.id;
  try {
    const res = await deleteAdminFeedback(target.id);
    feedbacks.value = feedbacks.value.filter((f) => f.id !== target.id);
    deletingFeedback.value = null;
    notify.success(res.message || 'بازخورد با موفقیت حذف شد.');
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'حذف بازخورد انجام نشد.'));
  } finally {
    feedbackDeleteBusyId.value = null;
  }
}

const stats = computed(() => {
  const total = users.value.length;
  const admins = users.value.filter((u) => u.role === 'Admin').length;
  const verified = users.value.filter((u) => u.isPhoneVerified).length;
  const unverified = total - verified;
  return { total, admins, verified, unverified };
});

const filterTabs = computed(() => [
  { key: 'all' as const, label: 'همه کاربران', count: stats.value.total },
  { key: 'admins' as const, label: 'مدیران', count: stats.value.admins },
  { key: 'unverified' as const, label: 'تایید نشده', count: stats.value.unverified },
]);

const filteredUsers = computed(() => {
  const q = toEnglishDigits(searchQuery.value).trim().toLowerCase().replace(/^@/, '');

  return users.value.filter((u) => {
    if (activeFilter.value === 'admins' && u.role !== 'Admin') return false;
    if (activeFilter.value === 'unverified' && u.isPhoneVerified) return false;

    if (!q) return true;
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

function formatGenderLabel(gender: UserGender): string {
  switch (gender) {
    case 'male':
      return 'مرد';
    case 'female':
      return 'زن';
    default:
      return 'اعلام نشده';
  }
}

function openRelationsModal(user: AdminUserSummary) {
  relationsUser.value = user;
  relationsModalOpen.value = true;
}

function openEditModal(user: AdminUserSummary) {
  editingUser.value = user;
  editModalOpen.value = true;
}

async function handleUserUpdated(updated: AdminUserSummary) {
  const idx = users.value.findIndex((u) => u.id === updated.id);
  if (idx !== -1) {
    users.value[idx] = updated;
  } else {
    users.value.unshift(updated);
  }
  if (updated.id === auth.user.value?.id) {
    await auth.fetchMe();
  }
}

function requestDeleteUser(user: AdminUserSummary) {
  if (user.id === auth.user.value?.id) return;
  deletingUser.value = user;
  deleteDialogOpen.value = true;
}

async function confirmDeleteUser() {
  if (!deletingUser.value || deletingBusy.value) return;
  const target = deletingUser.value;
  deletingBusy.value = true;
  try {
    const res = await deleteUser(target.id);
    users.value = users.value.filter((u) => u.id !== target.id);
    deleteDialogOpen.value = false;
    deletingUser.value = null;
    notify.success(res.message || 'حساب کاربری با موفقیت حذف شد.');
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    notify.error(fetchErr?.data?.message || 'امکان حذف این کاربر وجود ندارد.');
  } finally {
    deletingBusy.value = false;
  }
}
</script>

<template>
  <div
    v-if="auth.isAdmin.value"
    dir="rtl"
    class="mx-auto w-full max-w-7xl px-4 py-6 pb-16 sm:px-6 lg:px-8"
  >
    <!-- Section Switcher -->
    <div class="mb-4 flex flex-wrap items-center gap-2 rounded-2xl border border-box-300 bg-box-primary p-1.5 shadow-sm sm:inline-flex">
      <button
        type="button"
        class="inline-flex flex-1 sm:flex-initial cursor-pointer items-center justify-center gap-2 rounded-xl px-4 py-2 text-xs sm:text-sm font-semibold transition"
        :class="
          activeSection === 'users'
            ? 'bg-accent-500 text-white shadow-sm'
            : 'text-primary-500 hover:bg-box-secondary'
        "
        @click="activeSection = 'users'"
      >
        <IconAccountGroup class="h-4 w-4" />
        <span>مدیریت کاربران</span>
        <span class="rounded-full bg-black/15 px-2 py-0.5 text-[11px]">
          {{ faNum(stats.total) }}
        </span>
      </button>

      <button
        type="button"
        class="inline-flex flex-1 sm:flex-initial cursor-pointer items-center justify-center gap-2 rounded-xl px-4 py-2 text-xs sm:text-sm font-semibold transition"
        :class="
          activeSection === 'feedback'
            ? 'bg-accent-500 text-white shadow-sm'
            : 'text-primary-500 hover:bg-box-secondary'
        "
        @click="activeSection = 'feedback'"
      >
        <IconFeedback class="h-4 w-4" />
        <span>بازخورد و نظرات</span>
        <span
          class="rounded-full px-2 py-0.5 text-[11px]"
          :class="
            activeSection === 'feedback'
              ? 'bg-black/15'
              : feedbackStats.unreplied > 0
                ? 'bg-amber-500/20 text-amber-600 dark:text-amber-400'
                : 'bg-box-secondary text-primary-500'
          "
        >
          {{ faNum(feedbackStats.unreplied > 0 ? feedbackStats.unreplied : feedbackStats.total) }}
        </span>
      </button>
    </div>

    <template v-if="activeSection === 'users'">
    <!-- Summary Stats -->
    <div class="grid grid-cols-2 gap-3 sm:grid-cols-4">
      <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
        <span class="text-xs font-medium text-primary-400">کل کاربران</span>
        <p class="mt-1 text-2xl font-extrabold text-primary-700">{{ faNum(stats.total) }}</p>
      </div>
      <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
        <span class="text-xs font-medium text-primary-400">مدیران سیستم</span>
        <p class="mt-1 text-2xl font-extrabold text-accent-500">{{ faNum(stats.admins) }}</p>
      </div>
      <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
        <span class="text-xs font-medium text-primary-400">موبایل تایید شده</span>
        <p class="mt-1 text-2xl font-extrabold text-emerald-500">{{ faNum(stats.verified) }}</p>
      </div>
      <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
        <span class="text-xs font-medium text-primary-400">تایید نشده</span>
        <p class="mt-1 text-2xl font-extrabold text-amber-500">{{ faNum(stats.unverified) }}</p>
      </div>
    </div>

    <!-- Header & Search Card -->
    <div class="mt-4 rounded-3xl border border-box-300 bg-box-primary p-5 shadow-sm sm:p-6">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <div class="flex items-center gap-2">
            <IconShield class="h-5 w-5 text-accent-500" />
            <h1 class="text-lg font-extrabold text-primary-700 sm:text-xl">مدیریت کاربران</h1>
            <span
              class="rounded-full border border-box-300 bg-box-secondary px-2.5 py-0.5 text-xs font-semibold text-primary-500"
            >
              {{ faNum(filteredUsers.length) }} مورد
            </span>
          </div>
          <p class="mt-0.5 text-xs text-primary-400">
            مشاهده، ویرایش کامل مشخصات، کنترل نقش و دسترسی و مدیریت ارتباطات کاربران چیکادو
          </p>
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

      <div class="mt-4 flex flex-col gap-3 sm:flex-row sm:items-center">
        <!-- Search -->
        <div class="relative flex-1">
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

        <!-- Filters -->
        <div class="flex flex-wrap gap-1.5 rounded-2xl bg-box-secondary p-1">
          <button
            v-for="tab in filterTabs"
            :key="tab.key"
            type="button"
            class="inline-flex cursor-pointer items-center gap-1.5 rounded-xl px-3 py-1.5 text-xs font-semibold transition"
            :class="
              activeFilter === tab.key
                ? 'bg-accent-500 text-white shadow-sm'
                : 'text-primary-500 hover:bg-box-primary/60'
            "
            @click="activeFilter = tab.key"
          >
            <span>{{ tab.label }}</span>
            <span class="opacity-80">({{ faNum(tab.count) }})</span>
          </button>
        </div>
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
      {{ searchQuery.trim() || activeFilter !== 'all' ? 'کاربری با این مشخصات پیدا نشد.' : 'هنوز کاربری ثبت‌نام نکرده است.' }}
    </div>

    <template v-else>
      <!-- Desktop Table -->
      <div class="mt-5 hidden overflow-hidden rounded-3xl border border-box-300 bg-box-primary shadow-sm lg:block">
        <div class="overflow-x-auto">
          <table class="w-full text-right text-sm">
            <thead class="border-b border-box-300 bg-box-secondary/80 text-xs font-semibold text-primary-500">
              <tr>
                <th class="px-5 py-3.5">کاربر</th>
                <th class="px-4 py-3.5">نام کاربری</th>
                <th class="px-4 py-3.5">شماره موبایل</th>
                <th class="px-4 py-3.5">تولد / جنسیت</th>
                <th class="px-4 py-3.5">آمار شبکه</th>
                <th class="px-5 py-3.5 text-left">عملیات</th>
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
                          v-if="u.id === auth.user.value?.id"
                          class="rounded-full border border-box-300 bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-500"
                        >
                          شما
                        </span>
                        <span
                          v-if="!u.isPhoneVerified"
                          class="rounded-full border border-amber-500/30 bg-amber-500/10 px-2 py-0.5 text-[10px] font-medium text-amber-600 dark:text-amber-400"
                        >
                          تایید نشده
                        </span>
                      </div>
                      <p v-if="u.bio" class="mt-0.5 max-w-xs truncate text-[11px] text-primary-400">
                        {{ u.bio }}
                      </p>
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
                  <div>{{ formatBirthDate(u.birthDate) }}</div>
                  <div class="mt-0.5 text-[11px] text-primary-400">{{ formatGenderLabel(u.gender) }}</div>
                </td>

                <td class="px-4 py-3.5 text-xs text-primary-500">
                  <div>مخاطب: {{ faNum(u.contactsCount) }}</div>
                  <div class="mt-0.5 text-[11px] text-primary-400">
                    دنبال‌کننده: {{ faNum(u.followersCount) }} · دنبال‌شونده: {{ faNum(u.followingCount) }}
                  </div>
                </td>

                <td class="px-5 py-3.5 text-left">
                  <div class="inline-flex items-center gap-1.5">
                    <button
                      type="button"
                      class="inline-flex cursor-pointer items-center gap-1 rounded-full border border-box-300 bg-box-secondary px-3 py-1.5 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
                      @click="openEditModal(u)"
                    >
                      <IconPencil class="h-3.5 w-3.5" />
                      <span>ویرایش</span>
                    </button>

                    <button
                      type="button"
                      class="inline-flex cursor-pointer items-center gap-1 rounded-full bg-accent-500 px-3 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
                      @click="openRelationsModal(u)"
                    >
                      <IconAccountGroup class="h-3.5 w-3.5" />
                      <span>مخاطبین</span>
                    </button>

                    <button
                      type="button"
                      :disabled="u.id === auth.user.value?.id"
                      :title="u.id === auth.user.value?.id ? 'امکان حذف حساب خودتان وجود ندارد' : 'حذف کاربر'"
                      class="inline-flex cursor-pointer items-center justify-center rounded-full border border-red-500/25 bg-red-500/10 p-1.5 text-red-500 transition hover:bg-red-500/20 active:scale-95 disabled:cursor-not-allowed disabled:opacity-35"
                      aria-label="حذف کاربر"
                      @click="requestDeleteUser(u)"
                    >
                      <IconTrash class="h-4 w-4" />
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>

      <!-- Mobile / Tablet Cards -->
      <div class="mt-4 flex flex-col gap-3 lg:hidden">
        <div
          v-for="u in filteredUsers"
          :key="u.id"
          class="rounded-3xl border border-box-300 bg-box-primary p-4 shadow-sm"
        >
          <div class="flex items-start justify-between gap-3">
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
                    v-if="u.id === auth.user.value?.id"
                    class="rounded-full border border-box-300 bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-500"
                  >
                    شما
                  </span>
                  <span
                    v-if="!u.isPhoneVerified"
                    class="rounded-full border border-amber-500/30 bg-amber-500/10 px-2 py-0.5 text-[10px] font-medium text-amber-600 dark:text-amber-400"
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
              :disabled="u.id === auth.user.value?.id"
              class="flex h-8 w-8 flex-shrink-0 cursor-pointer items-center justify-center rounded-full border border-red-500/25 bg-red-500/10 text-red-500 transition hover:bg-red-500/20 active:scale-90 disabled:cursor-not-allowed disabled:opacity-35"
              aria-label="حذف کاربر"
              @click="requestDeleteUser(u)"
            >
              <IconTrash class="h-4 w-4" />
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
              <span class="block text-[11px] text-primary-400">تاریخ تولد / جنسیت</span>
              <span class="mt-0.5 block font-medium text-primary-700">
                {{ formatBirthDate(u.birthDate) }} ({{ formatGenderLabel(u.gender) }})
              </span>
            </div>
          </div>

          <div class="mt-3 flex gap-2">
            <button
              type="button"
              class="inline-flex flex-1 cursor-pointer items-center justify-center gap-1.5 rounded-full border border-box-300 bg-box-secondary py-2 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="openEditModal(u)"
            >
              <IconPencil class="h-3.5 w-3.5" />
              <span>ویرایش</span>
            </button>

            <button
              type="button"
              class="inline-flex flex-1 cursor-pointer items-center justify-center gap-1.5 rounded-full bg-accent-500 py-2 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
              @click="openRelationsModal(u)"
            >
              <IconAccountGroup class="h-3.5 w-3.5" />
              <span>مخاطبین</span>
            </button>
          </div>
        </div>
      </div>
    </template>
    </template>

    <!-- Feedback Management Section -->
    <template v-else>
      <div class="grid grid-cols-3 gap-3">
        <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
          <span class="text-xs font-medium text-primary-400">کل بازخوردها</span>
          <p class="mt-1 text-2xl font-extrabold text-primary-700">{{ faNum(feedbackStats.total) }}</p>
        </div>
        <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
          <span class="text-xs font-medium text-primary-400">در انتظار پاسخ</span>
          <p class="mt-1 text-2xl font-extrabold text-amber-500">{{ faNum(feedbackStats.unreplied) }}</p>
        </div>
        <div class="rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm">
          <span class="text-xs font-medium text-primary-400">پاسخ داده شده</span>
          <p class="mt-1 text-2xl font-extrabold text-emerald-500">{{ faNum(feedbackStats.replied) }}</p>
        </div>
      </div>

      <div class="mt-4 rounded-3xl border border-box-300 bg-box-primary p-5 shadow-sm sm:p-6">
        <div class="flex flex-wrap items-center justify-between gap-3">
          <div>
            <div class="flex items-center gap-2">
              <IconFeedback class="h-5 w-5 text-accent-500" />
              <h1 class="text-lg font-extrabold text-primary-700 sm:text-xl">مدیریت بازخورد و نظرات</h1>
              <span class="rounded-full border border-box-300 bg-box-secondary px-2.5 py-0.5 text-xs font-semibold text-primary-500">
                {{ faNum(filteredFeedbacks.length) }} مورد
              </span>
            </div>
            <p class="mt-0.5 text-xs text-primary-400">
              مشاهده نظرات و تصاویر ارسالی کاربران، ثبت پاسخ و حذف بازخوردها
            </p>
          </div>

          <button
            type="button"
            :disabled="feedbackRefreshing"
            class="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary px-3.5 py-2 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
            @click="refreshFeedbacks"
          >
            <IconRefresh class="h-4 w-4" :class="feedbackRefreshing ? 'animate-spin' : ''" />
            <span>به‌روزرسانی</span>
          </button>
        </div>

        <div class="mt-4 flex flex-col gap-3 sm:flex-row sm:items-center">
          <div class="relative flex-1">
            <IconSearch class="pointer-events-none absolute right-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-primary-350" />
            <input
              v-model="feedbackSearchQuery"
              type="text"
              placeholder="جستجو در متن بازخورد، نام یا نام کاربری..."
              class="w-full rounded-2xl border border-box-300 bg-box-secondary py-2.5 pr-10 pl-9 text-sm text-primary-700 placeholder-primary-350 outline-none transition focus:border-accent-500"
            />
            <button
              v-if="feedbackSearchQuery"
              type="button"
              class="absolute left-3 top-1/2 -translate-y-1/2 cursor-pointer text-primary-400 hover:text-primary-600"
              aria-label="پاک کردن جستجو"
              @click="feedbackSearchQuery = ''"
            >
              <IconClose class="h-4 w-4" />
            </button>
          </div>

          <div class="flex flex-wrap gap-1.5 rounded-2xl bg-box-secondary p-1">
            <button
              v-for="tab in feedbackFilterTabs"
              :key="tab.key"
              type="button"
              class="inline-flex cursor-pointer items-center gap-1.5 rounded-xl px-3 py-1.5 text-xs font-semibold transition"
              :class="
                feedbackFilter === tab.key
                  ? 'bg-accent-500 text-white shadow-sm'
                  : 'text-primary-500 hover:bg-box-primary/60'
              "
              @click="feedbackFilter = tab.key"
            >
              <span>{{ tab.label }}</span>
              <span class="opacity-80">({{ faNum(tab.count) }})</span>
            </button>
          </div>
        </div>
      </div>

      <div
        v-if="feedbackLoadError && feedbacks.length === 0"
        class="mt-5 rounded-3xl border border-box-300 bg-box-primary p-8 text-center shadow-sm"
      >
        <p class="text-sm font-semibold text-red-500">{{ feedbackLoadError }}</p>
        <button
          type="button"
          class="mt-4 cursor-pointer rounded-full bg-accent-500 px-5 py-2 text-xs font-semibold text-white transition active:scale-95"
          @click="refreshFeedbacks"
        >
          تلاش مجدد
        </button>
      </div>

      <div v-else class="mt-5">
        <FeedbackList
          :items="filteredFeedbacks"
          :is-admin="true"
          :loading="feedbackStatus === 'pending'"
          :reply-busy-id="feedbackReplyBusyId"
          :delete-busy-id="feedbackDeleteBusyId"
          :empty-text="
            feedbackSearchQuery.trim() || feedbackFilter !== 'all'
              ? 'بازخوردی با این فیلتر پیدا نشد.'
              : 'هنوز بازخوردی از کاربران ثبت نشده است.'
          "
          @reply="handleAdminReplyFeedback"
          @delete="deletingFeedback = $event"
        />
      </div>
    </template>

    <ConfirmDialog
      :open="deletingFeedback !== null"
      title="حذف بازخورد"
      :message="
        deletingFeedback
          ? `آیا از حذف بازخورد «${deletingFeedback.author.name}» (@${deletingFeedback.author.username}) مطمئن هستید؟`
          : ''
      "
      confirm-text="حذف بازخورد"
      :busy="feedbackDeleteBusyId !== null"
      @confirm="confirmDeleteFeedback"
      @cancel="deletingFeedback = null"
    />

    <AdminEditUserModal
      :open="editModalOpen"
      :user="editingUser"
      :current-admin-id="auth.user.value?.id"
      @close="editModalOpen = false"
      @updated="handleUserUpdated"
    />

    <AdminUserRelationsModal
      :open="relationsModalOpen"
      :user="relationsUser"
      @close="relationsModalOpen = false"
    />

    <ConfirmDialog
      :open="deleteDialogOpen"
      title="حذف حساب کاربری"
      :message="
        deletingUser
          ? `آیا از حذف کامل حساب «${deletingUser.name}» (@${deletingUser.username}) مطمئن هستید؟ تمامی لیست‌های کادو، مخاطبین و اطلاعات این کاربر حذف می‌شود و قابل بازگشت نیست.`
          : ''
      "
      confirm-text="حذف دائمی کاربر"
      :busy="deletingBusy"
      @confirm="confirmDeleteUser"
      @cancel="deleteDialogOpen = false"
    />
  </div>
</template>
