<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconSearch from '~icons/mdi/magnify';
import type { AdminUserRelations, AdminUserSummary } from '~~/shared/types';
import { formatIranPhoneForDisplay, faNum } from '~/utils/format';
import { toEnglishDigits } from '~/utils/username';

type RelationTab = 'contacts' | 'followers' | 'following';

interface RelationDisplayRow {
  key: string;
  userId: string;
  primaryName: string;
  secondaryName: string | null;
  username: string;
  phoneNumber: string;
  avatar: string;
}

const props = defineProps<{
  open: boolean;
  user: AdminUserSummary | null;
}>();

const emit = defineEmits<{
  (e: 'close'): void;
}>();

const { getUserRelations } = useAdmin();
const webBaseUrl = (useRuntimeConfig().public.webUrl || 'http://127.0.0.1:3000').replace(/\/$/, '');

const activeTab = ref<RelationTab>('contacts');
const searchQuery = ref('');
const loading = ref(false);
const errorMessage = ref('');
const relations = ref<AdminUserRelations | null>(null);
let activeRequestSeq = 0;

const tabs = computed(() => [
  {
    key: 'contacts' as const,
    label: 'مخاطبین',
    count: relations.value?.contacts.length ?? props.user?.contactsCount ?? 0,
  },
  {
    key: 'followers' as const,
    label: 'دنبال‌کننده‌ها',
    count: relations.value?.followers.length ?? props.user?.followersCount ?? 0,
  },
  {
    key: 'following' as const,
    label: 'دنبال‌شونده‌ها',
    count: relations.value?.following.length ?? props.user?.followingCount ?? 0,
  },
]);

const activeRows = computed<RelationDisplayRow[]>(() => {
  if (!relations.value) return [];

  if (activeTab.value === 'contacts') {
    return relations.value.contacts.map((c) => ({
      key: `c:${c.contactId}`,
      userId: c.userId,
      primaryName: c.savedName || c.name,
      secondaryName: c.savedName && c.savedName !== c.name ? c.name : null,
      username: c.username,
      phoneNumber: c.phoneNumber,
      avatar: c.avatar,
    }));
  }

  const list =
    activeTab.value === 'followers' ? relations.value.followers : relations.value.following;

  return list.map((f) => ({
    key: `${activeTab.value}:${f.userId}`,
    userId: f.userId,
    primaryName: f.name,
    secondaryName: null,
    username: f.username,
    phoneNumber: f.phoneNumber,
    avatar: f.avatar,
  }));
});

const filteredRows = computed(() => {
  const q = toEnglishDigits(searchQuery.value).trim().toLowerCase().replace(/^@/, '');
  if (!q) return activeRows.value;

  return activeRows.value.filter((row) => {
    const displayPhone = formatIranPhoneForDisplay(row.phoneNumber).toLowerCase();
    return (
      row.primaryName.toLowerCase().includes(q) ||
      (row.secondaryName?.toLowerCase().includes(q) ?? false) ||
      row.username.toLowerCase().includes(q) ||
      row.phoneNumber.toLowerCase().includes(q) ||
      displayPhone.includes(q)
    );
  });
});

const emptyStateText = computed(() => {
  if (searchQuery.value.trim()) {
    return 'موردی با این جستجو پیدا نشد.';
  }
  switch (activeTab.value) {
    case 'contacts':
      return 'این کاربر هنوز مخاطبی ثبت نکرده است.';
    case 'followers':
      return 'این کاربر هنوز دنبال‌کننده‌ای ندارد.';
    case 'following':
      return 'این کاربر هنوز کسی را دنبال نمی‌کند.';
  }
});

async function loadRelations(targetUserId: string) {
  const seq = ++activeRequestSeq;
  loading.value = true;
  errorMessage.value = '';
  relations.value = null;

  try {
    const data = await getUserRelations(targetUserId);
    if (seq === activeRequestSeq) {
      relations.value = data;
    }
  } catch {
    if (seq === activeRequestSeq) {
      errorMessage.value = 'خطا در دریافت اطلاعات مخاطبین و دنبال‌کننده‌ها.';
    }
  } finally {
    if (seq === activeRequestSeq) {
      loading.value = false;
    }
  }
}

watch(
  () => [props.open, props.user?.id] as const,
  ([isOpen, userId]) => {
    if (!isOpen || !userId) {
      activeRequestSeq++;
      relations.value = null;
      errorMessage.value = '';
      loading.value = false;
      return;
    }
    activeTab.value = 'contacts';
    searchQuery.value = '';
    void loadRelations(userId);
  },
  { immediate: true }
);

function handleKeyDown(event: KeyboardEvent) {
  if (event.key === 'Escape' && props.open) {
    emit('close');
  }
}

onMounted(() => {
  document.addEventListener('keydown', handleKeyDown);
});

onBeforeUnmount(() => {
  document.removeEventListener('keydown', handleKeyDown);
});
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <div
        v-if="open && user"
        class="fixed inset-0 z-50 flex items-end justify-center bg-black/45 p-0 backdrop-blur-sm sm:items-center sm:p-4"
        @click.self="emit('close')"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          aria-labelledby="admin-relations-modal-title"
          class="flex max-h-[88vh] w-full flex-col overflow-hidden rounded-t-3xl border border-box-300 bg-background-secondary shadow-2xl sm:max-w-xl sm:rounded-3xl"
        >
          <!-- Header -->
          <div class="flex items-center justify-between gap-3 border-b border-box-300 bg-box-primary px-5 py-4">
            <div class="flex min-w-0 items-center gap-3">
              <img
                :src="user.avatar"
                :alt="user.name"
                class="h-11 w-11 flex-shrink-0 rounded-full border border-box-300 object-cover"
              />
              <div class="min-w-0">
                <h2
                  id="admin-relations-modal-title"
                  class="truncate text-sm font-bold text-primary-700 sm:text-base"
                >
                  {{ user.name }}
                </h2>
                <div class="mt-0.5 flex flex-wrap items-center gap-2 text-xs text-primary-400">
                  <span dir="ltr">@{{ user.username }}</span>
                  <span>•</span>
                  <span dir="ltr">{{ formatIranPhoneForDisplay(user.phoneNumber) }}</span>
                </div>
              </div>
            </div>

            <button
              type="button"
              class="flex h-8 w-8 flex-shrink-0 cursor-pointer items-center justify-center rounded-full bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90"
              aria-label="بستن"
              @click="emit('close')"
            >
              <IconClose class="h-4 w-4" />
            </button>
          </div>

          <!-- Tabs -->
          <div class="flex gap-1.5 border-b border-box-300 bg-box-primary px-4 py-2.5">
            <button
              v-for="tab in tabs"
              :key="tab.key"
              type="button"
              class="flex-1 cursor-pointer rounded-full py-2 text-xs font-semibold transition"
              :class="
                activeTab === tab.key
                  ? 'bg-accent-500 text-white shadow-sm'
                  : 'text-primary-400 hover:bg-box-secondary hover:text-primary-600'
              "
              @click="activeTab = tab.key"
            >
              {{ tab.label }} ({{ faNum(tab.count) }})
            </button>
          </div>

          <!-- Search inside modal -->
          <div class="border-b border-box-300 bg-box-primary/70 px-4 py-2.5">
            <div class="relative">
              <IconSearch class="pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-primary-350" />
              <input
                v-model="searchQuery"
                type="text"
                placeholder="جستجو در این لیست..."
                class="w-full rounded-2xl border border-box-300 bg-box-secondary py-2 pr-9 pl-8 text-xs text-primary-700 placeholder-primary-350 outline-none transition focus:border-accent-500"
              />
              <button
                v-if="searchQuery"
                type="button"
                class="absolute left-2.5 top-1/2 -translate-y-1/2 cursor-pointer text-primary-400 hover:text-primary-600"
                aria-label="پاک کردن جستجو"
                @click="searchQuery = ''"
              >
                <IconClose class="h-3.5 w-3.5" />
              </button>
            </div>
          </div>

          <!-- Content -->
          <div class="flex-1 overflow-y-auto p-4">
            <div v-if="loading" class="flex justify-center py-12">
              <div class="h-8 w-8 animate-spin rounded-full border-4 border-box-300 border-t-accent-500" />
            </div>

            <div v-else-if="errorMessage" class="py-10 text-center">
              <p class="text-xs font-medium text-red-500">{{ errorMessage }}</p>
              <button
                type="button"
                class="mt-3 cursor-pointer rounded-full bg-accent-500 px-4 py-1.5 text-xs font-semibold text-white transition active:scale-95"
                @click="loadRelations(user.id)"
              >
                تلاش مجدد
              </button>
            </div>

            <div
              v-else-if="filteredRows.length === 0"
              class="py-12 text-center text-xs text-primary-350"
            >
              {{ emptyStateText }}
            </div>

            <div v-else class="flex flex-col gap-2.5">
              <div
                v-for="row in filteredRows"
                :key="row.key"
                class="flex items-center justify-between gap-3 rounded-2xl border border-box-300 bg-box-primary px-3.5 py-2.5 shadow-sm"
              >
                <div class="flex min-w-0 items-center gap-3">
                  <img
                    :src="row.avatar"
                    :alt="row.primaryName"
                    class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 object-cover"
                  />
                  <div class="min-w-0">
                    <div class="flex flex-wrap items-center gap-1.5">
                      <span class="truncate text-sm font-semibold text-primary-700">
                        {{ row.primaryName }}
                      </span>
                      <span
                        v-if="row.secondaryName"
                        class="truncate text-[11px] text-primary-400"
                      >
                        ({{ row.secondaryName }})
                      </span>
                    </div>
                    <div class="mt-0.5 flex flex-wrap items-center gap-2 text-xs text-primary-400">
                      <span dir="ltr">@{{ row.username }}</span>
                      <span>•</span>
                      <span dir="ltr">{{ formatIranPhoneForDisplay(row.phoneNumber) }}</span>
                    </div>
                  </div>
                </div>

                <a
                  :href="`${webBaseUrl}/users/${row.userId}`"
                  target="_blank"
                  rel="noopener noreferrer"
                  class="flex-shrink-0 rounded-full border border-box-300 bg-box-secondary px-3 py-1.5 text-[11px] font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
                >
                  پروفایل
                </a>
              </div>
            </div>
          </div>
        </div>
      </div>
    </Teleport>
  </ClientOnly>
</template>
