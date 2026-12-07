<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconMagnify from '~icons/mdi/magnify';
import IconStar from '~icons/mdi/star';
import IconCheck from '~icons/mdi/check';
import IconPlus from '~icons/mdi/plus';
import IconTrash from '~icons/mdi/trash-can-outline';
import type { CloseFriendUser } from '~~/shared/types';

const props = defineProps<{
  open: boolean;
}>();

const emit = defineEmits<{
  (e: 'close'): void;
  (e: 'updated', count: number): void;
}>();

const { getCloseFriends, addCloseFriend, removeCloseFriend } = useWishlist();
const { currentUserId, searchUsers, getFollowers } = useUsers();
const { contacts, fetchContacts } = useContacts();
const notify = useNotify();

const selected = ref<CloseFriendUser[]>([]);
const suggestions = ref<CloseFriendUser[]>([]);
const searchQuery = ref('');
const searchResults = ref<CloseFriendUser[]>([]);
const loading = ref(false);
const searching = ref(false);
const busyMap = ref<Record<string, boolean>>({});

const selectedIds = computed(() => new Set(selected.value.map((u) => u.id)));

let searchTimer: ReturnType<typeof setTimeout> | null = null;

watch(
  () => props.open,
  (isOpen) => {
    if (isOpen) {
      searchQuery.value = '';
      searchResults.value = [];
      void loadInitial();
    }
  },
  { immediate: true }
);

watch(searchQuery, (q) => {
  if (searchTimer) clearTimeout(searchTimer);
  const trimmed = q.trim();
  if (!trimmed) {
    searchResults.value = [];
    searching.value = false;
    return;
  }
  searching.value = true;
  searchTimer = setTimeout(() => {
    void runSearch(trimmed);
  }, 250);
});

async function loadInitial() {
  loading.value = true;
  try {
    const myId = currentUserId.value;
    const [cfList, followerList] = await Promise.all([
      getCloseFriends(),
      myId ? getFollowers(myId).catch(() => []) : Promise.resolve([]),
      fetchContacts().catch(() => []),
    ]);

    selected.value = cfList;
    emit('updated', cfList.length);

    const map = new Map<string, CloseFriendUser>();
    for (const c of contacts.value) {
      if (c.userId !== myId) {
        map.set(c.userId, {
          id: c.userId,
          name: c.name,
          username: c.username,
          avatar: c.avatar,
        });
      }
    }
    for (const f of followerList) {
      if (f.id !== myId && !map.has(f.id)) {
        map.set(f.id, {
          id: f.id,
          name: f.name,
          username: f.username,
          avatar: f.avatar,
        });
      }
    }
    suggestions.value = Array.from(map.values());
  } catch {
    notify.error('خطا در دریافت لیست کلوز فرند');
  } finally {
    loading.value = false;
  }
}

async function runSearch(q: string) {
  try {
    const res = await searchUsers(q);
    searchResults.value = res
      .filter((u) => u.id !== currentUserId.value)
      .map((u) => ({
        id: u.id,
        name: u.name,
        username: u.username,
        avatar: u.avatar,
      }));
  } catch {
    searchResults.value = [];
  } finally {
    searching.value = false;
  }
}

async function toggleUser(user: CloseFriendUser) {
  if (busyMap.value[user.id]) return;
  const isSelected = selectedIds.value.has(user.id);
  busyMap.value[user.id] = true;

  try {
    if (isSelected) {
      await removeCloseFriend(user.id);
      selected.value = selected.value.filter((u) => u.id !== user.id);
      notify.success(`${user.name} از کلوز فرند حذف شد`);
    } else {
      const added = await addCloseFriend(user.id);
      if (!selectedIds.value.has(added.id)) {
        selected.value = [added, ...selected.value];
      }
      notify.success(`${added.name} به کلوز فرند اضافه شد`);
    }
    emit('updated', selected.value.length);
  } catch {
    notify.error('به‌روزرسانی لیست کلوز فرند انجام نشد');
  } finally {
    busyMap.value[user.id] = false;
  }
}

const candidateList = computed(() =>
  searchQuery.value.trim() ? searchResults.value : suggestions.value
);
</script>

<template>
  <Teleport to="body">
    <Transition
      enter-active-class="transition-opacity duration-200"
      leave-active-class="transition-opacity duration-150"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div
        v-if="open"
        class="fixed inset-0 z-[100] flex items-end justify-center bg-black/45 p-0 backdrop-blur-sm sm:items-center sm:p-4"
        @click.self="emit('close')"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          aria-label="مدیریت کلوز فرند"
          class="flex max-h-[88vh] w-full flex-col overflow-hidden rounded-t-3xl border border-box-300 bg-box-primary shadow-2xl sm:max-w-md sm:rounded-3xl"
        >
          <div class="flex items-center justify-between border-b border-box-300/70 px-5 py-4">
            <div class="flex items-center gap-2">
              <span class="flex h-8 w-8 items-center justify-center rounded-full bg-emerald-500/15 text-emerald-600 dark:text-emerald-400">
                <IconStar class="h-4 w-4" />
              </span>
              <div>
                <h2 class="text-sm font-bold text-primary-700">دوستان نزدیک (کلوز فرند)</h2>
                <p class="text-[11px] text-primary-400">
                  فقط افراد این لیست، لیست کادو دوم شما را می‌بینند
                </p>
              </div>
            </div>
            <button
              type="button"
              class="flex h-8 w-8 items-center justify-center rounded-full bg-box-secondary text-primary-500 hover:bg-box-tertiary"
              aria-label="بستن"
              @click="emit('close')"
            >
              <IconClose class="h-4 w-4" />
            </button>
          </div>

          <!-- Search bar -->
          <div class="border-b border-box-300/60 px-4 py-3">
            <div class="flex items-center gap-2 rounded-xl border border-box-300 bg-box-secondary px-3 py-2">
              <IconMagnify class="h-4 w-4 flex-shrink-0 text-primary-400" />
              <input
                v-model="searchQuery"
                type="text"
                placeholder="جستجوی کاربر (حتی اگر دنبال نکرده باشد)..."
                class="w-full bg-transparent text-xs text-primary-600 outline-none placeholder:text-primary-350"
              />
            </div>
          </div>

          <div class="flex-1 overflow-y-auto px-4 py-3 space-y-4">
            <div v-if="loading" class="flex justify-center py-8">
              <div class="h-7 w-7 animate-spin rounded-full border-2 border-box-300 border-t-accent-500"></div>
            </div>

            <template v-else>
              <!-- Selected close friends -->
              <section v-if="selected.length">
                <h3 class="mb-2 text-xs font-semibold text-primary-400">
                  افراد انتخاب‌شده ({{ selected.length.toLocaleString('fa-IR') }})
                </h3>
                <ul class="flex flex-col gap-2">
                  <li
                    v-for="u in selected"
                    :key="`sel-${u.id}`"
                    class="flex items-center justify-between gap-2 rounded-2xl border border-emerald-500/30 bg-emerald-500/5 p-2.5"
                  >
                    <div class="flex min-w-0 items-center gap-2.5">
                      <img
                        :src="u.avatar"
                        alt=""
                        class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 object-cover"
                      />
                      <div class="min-w-0">
                        <p class="truncate text-sm font-semibold text-primary-700">{{ u.name }}</p>
                        <p class="truncate text-xs text-primary-400" dir="ltr">@{{ u.username }}</p>
                      </div>
                    </div>

                    <button
                      type="button"
                      :disabled="busyMap[u.id]"
                      class="flex items-center gap-1 rounded-full border border-red-300/70 px-3 py-1.5 text-xs font-medium text-red-500 transition hover:bg-red-500/10 active:scale-95 disabled:opacity-50"
                      @click="toggleUser(u)"
                    >
                      <IconTrash class="h-3.5 w-3.5" />
                      حذف
                    </button>
                  </li>
                </ul>
              </section>

              <!-- Search results or suggestions -->
              <section>
                <h3 class="mb-2 text-xs font-semibold text-primary-400">
                  {{ searchQuery.trim() ? 'نتایج جستجو' : 'پیشنهاد از مخاطبین و دنبال‌کننده‌ها' }}
                </h3>

                <div v-if="searching" class="py-4 text-center text-xs text-primary-350">
                  در حال جستجو...
                </div>

                <ul v-else-if="candidateList.length" class="flex flex-col gap-2">
                  <li
                    v-for="u in candidateList"
                    :key="`cand-${u.id}`"
                    class="flex items-center justify-between gap-2 rounded-2xl bg-box-secondary/60 p-2.5"
                  >
                    <div class="flex min-w-0 items-center gap-2.5">
                      <img
                        :src="u.avatar"
                        alt=""
                        class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 object-cover"
                      />
                      <div class="min-w-0">
                        <p class="truncate text-sm font-semibold text-primary-700">{{ u.name }}</p>
                        <p class="truncate text-xs text-primary-400" dir="ltr">@{{ u.username }}</p>
                      </div>
                    </div>

                    <button
                      type="button"
                      :disabled="busyMap[u.id]"
                      class="flex flex-shrink-0 items-center gap-1 rounded-full px-3.5 py-1.5 text-xs font-semibold transition active:scale-95 disabled:opacity-50"
                      :class="
                        selectedIds.has(u.id)
                          ? 'bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                          : 'bg-accent-500 text-white hover:bg-accent-600'
                      "
                      @click="toggleUser(u)"
                    >
                      <IconCheck v-if="selectedIds.has(u.id)" class="h-3.5 w-3.5" />
                      <IconPlus v-else class="h-3.5 w-3.5" />
                      {{ selectedIds.has(u.id) ? 'در لیست است' : 'افزودن' }}
                    </button>
                  </li>
                </ul>

                <p v-else class="py-6 text-center text-xs text-primary-350">
                  {{
                    searchQuery.trim()
                      ? 'کاربری با این مشخصات پیدا نشد.'
                      : 'برای افزودن افراد، نام یا آیدی آن‌ها را در کادر بالا جستجو کنید.'
                  }}
                </p>
              </section>
            </template>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
