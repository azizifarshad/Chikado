<script lang="ts" setup>
import IconSearch from '~icons/mdi/magnify';
import IconClose from '~icons/mdi/close';
import IconPlus from '~icons/mdi/plus';
import IconPencil from '~icons/mdi/pencil-outline';
import IconTrash from '~icons/mdi/trash-can-outline';
import IconCheck from '~icons/mdi/check';
import IconDots from '~icons/mdi/dots-horizontal';
import ContactSheet from '~/components/contacts/ContactSheet.vue';
import PhoneBookSection from '~/components/contacts/PhoneBookSection.vue';
import type {
  Contact,
  FollowRelationStatus,
  FollowUserItem,
  MatchedPhoneUser,
  ProfileUser,
} from '~~/shared/types';

const { contacts, isContact, addContact, updateContact, removeContact, fetchContacts, applyFollowUpdate } =
  useContacts();
const {
  searchUsers,
  currentUserId,
  setFollow,
  getFollowing,
  acceptFollowRequest,
  rejectFollowRequest,
} = useUsers();
const { fetchNotifications } = useNotifications();
const { followEventSeq } = useRealtime();
const notify = useNotify();

const { data: initialContacts } = await useApiFetch<Contact[]>('/api/v1/contacts');
watch(
  initialContacts,
  (val) => {
    if (val) {
      contacts.value = val;
    }
  },
  { immediate: true }
);

const followingList = ref<FollowUserItem[]>([]);
const busyUsers = ref<Record<string, boolean>>({});
const pendingUnfollow = ref<{ userId: string; name: string; status: FollowRelationStatus } | null>(null);

async function refreshFollowing() {
  if (!currentUserId.value) return;
  try {
    followingList.value = await getFollowing(currentUserId.value);
  } catch {
    // Keep existing list on transient errors.
  }
}

onMounted(() => {
  void fetchContacts();
  void refreshFollowing();
  document.addEventListener('pointerdown', handleDocumentPointerDown);
  document.addEventListener('keydown', handleDocumentKeyDown);
});

onBeforeUnmount(() => {
  document.removeEventListener('pointerdown', handleDocumentPointerDown);
  document.removeEventListener('keydown', handleDocumentKeyDown);
});

const query = ref('');
const remoteResults = ref<ProfileUser[]>([]);
const searching = ref(false);

const norm = (s: string) => s.trim().toLowerCase().replace(/^@/, '');

// ۱) جستجوی محلی بین مخاطبین
const filteredContacts = computed(() => {
  const q = norm(query.value);
  if (!q) return contacts.value;
  return contacts.value.filter(
    (c) =>
      c.name.toLowerCase().includes(q) || c.username.toLowerCase().includes(q)
  );
});

// دنبال‌شونده‌هایی که هنوز در دفترچه مخاطبین ذخیره نشده‌اند
const extraFollowing = computed(() => {
  const q = norm(query.value);
  return followingList.value.filter((u) => {
    if (u.id === currentUserId.value || isContact(u.id)) return false;
    if (!q) return true;
    return u.name.toLowerCase().includes(q) || u.username.toLowerCase().includes(q);
  });
});

// ۲) جستجوی سراسری کاربران چیکادو (با debounce)
let timer: ReturnType<typeof setTimeout> | undefined;
watch(query, (q) => {
  clearTimeout(timer);
  if (norm(q).length < 2) {
    remoteResults.value = [];
    searching.value = false;
    return;
  }
  searching.value = true;
  timer = setTimeout(async () => {
    const res = await searchUsers(q);
    if (q === query.value) {
      remoteResults.value = res.filter((u) => u.id !== currentUserId.value);
      searching.value = false;
    }
  }, 300);
});

watch(followEventSeq, () => {
  void fetchContacts();
  void refreshFollowing();
  const q = norm(query.value);
  if (q.length >= 2) {
    void searchUsers(query.value).then((res) => {
      if (norm(query.value) === q) {
        remoteResults.value = res.filter((u) => u.id !== currentUserId.value);
      }
    });
  }
});

// نتایج سراسری را همراه مخاطب متناظر (در صورت وجود) نشان بده
const otherUsers = computed(() =>
  remoteResults.value.map((u) => ({
    user: u,
    contact: contacts.value.find((c) => c.userId === u.id) ?? null,
  }))
);

function syncUserFollowLocally(
  userId: string,
  patch: {
    followStatus: FollowRelationStatus;
    incomingFollowStatus: FollowRelationStatus;
    isFollowing: boolean;
    isMutualFollow: boolean;
  }
) {
  applyFollowUpdate(userId, patch);

  const remoteIdx = remoteResults.value.findIndex((u) => u.id === userId);
  if (remoteIdx !== -1) {
    remoteResults.value[remoteIdx] = {
      ...remoteResults.value[remoteIdx]!,
      ...patch,
    };
  }

  const followIdx = followingList.value.findIndex((u) => u.id === userId);
  if (followIdx !== -1) {
    if (!patch.isFollowing) {
      followingList.value.splice(followIdx, 1);
    } else {
      followingList.value[followIdx] = {
        ...followingList.value[followIdx]!,
        ...patch,
      };
    }
  }
}

async function executeFollowToggle(userId: string, nextFollow: boolean) {
  if (busyUsers.value[userId]) return;
  busyUsers.value[userId] = true;
  try {
    const res = await setFollow(userId, nextFollow);
    if (res) {
      syncUserFollowLocally(userId, {
        followStatus: res.followStatus,
        incomingFollowStatus: res.incomingFollowStatus,
        isFollowing: res.isFollowing,
        isMutualFollow: res.isMutualFollow,
      });
      if (nextFollow) {
        notify.success(
          res.followStatus === 'accepted'
            ? 'اکنون این کاربر را دنبال می‌کنید'
            : 'درخواست دنبال کردن ارسال شد'
        );
      } else {
        notify.info('وضعیت دنبال کردن به‌روزرسانی شد');
      }
      void refreshFollowing();
    }
  } catch {
    notify.error('به‌روزرسانی وضعیت دنبال کردن انجام نشد');
  } finally {
    busyUsers.value[userId] = false;
  }
}

function handleFollowClick(
  userId: string,
  name: string,
  item: { followStatus?: FollowRelationStatus; isFollowing?: boolean }
) {
  const status = resolveOutgoingFollowStatus(item);
  if (status === 'none') {
    void executeFollowToggle(userId, true);
    return;
  }
  pendingUnfollow.value = { userId, name, status };
}

async function confirmUnfollow() {
  const target = pendingUnfollow.value;
  if (!target) return;
  pendingUnfollow.value = null;
  await executeFollowToggle(target.userId, false);
}

async function handleRespondIncoming(userId: string, name: string, accept: boolean) {
  if (busyUsers.value[userId]) return;
  busyUsers.value[userId] = true;
  try {
    const res = accept
      ? await acceptFollowRequest(userId)
      : await rejectFollowRequest(userId);
    syncUserFollowLocally(userId, {
      followStatus: res.followStatus,
      incomingFollowStatus: res.incomingFollowStatus,
      isFollowing: res.isFollowing,
      isMutualFollow: res.isMutualFollow,
    });
    void fetchNotifications(true);
    notify.success(accept ? `درخواست ${name} تایید شد` : 'درخواست رد شد');
  } catch {
    notify.error('ثبت پاسخ انجام نشد');
  } finally {
    busyUsers.value[userId] = false;
  }
}

async function handleAddAndFollow(u: ProfileUser) {
  if (busyUsers.value[u.id]) return;
  busyUsers.value[u.id] = true;
  try {
    const created = await addContact(u);
    if (!created) {
      notify.error('افزودن مخاطب انجام نشد');
      return;
    }

    const currentStatus = resolveOutgoingFollowStatus(u);
    if (currentStatus === 'none') {
      try {
        const res = await setFollow(u.id, true);
        if (res) {
          syncUserFollowLocally(u.id, {
            followStatus: res.followStatus,
            incomingFollowStatus: res.incomingFollowStatus,
            isFollowing: res.isFollowing,
            isMutualFollow: res.isMutualFollow,
          });
          notify.success('به مخاطبین اضافه شد و درخواست دنبال کردن ارسال شد');
          return;
        }
      } catch {
        notify.info('به مخاطبین اضافه شد، اما ارسال درخواست دنبال کردن ناموفق بود');
        return;
      }
    }

    notify.success('به مخاطبین اضافه شد');
  } finally {
    busyUsers.value[u.id] = false;
  }
}

async function handleSaveMatchedPhoneContact(u: MatchedPhoneUser) {
  await handleSaveFollowerAsContact({
    id: u.userId,
    name: u.name,
    username: u.username,
    avatar: u.avatar,
    isFollowing: !!u.isFollowing,
    followStatus: u.followStatus,
    incomingFollowStatus: u.incomingFollowStatus,
    isMutualFollow: u.isMutualFollow,
  });
}

async function handleSaveFollowerAsContact(u: FollowUserItem) {
  if (busyUsers.value[u.id]) return;
  busyUsers.value[u.id] = true;
  try {
    const created = await addContact({
      id: u.id,
      name: u.name,
      username: u.username,
      avatar: u.avatar,
      cover: '',
      followers: 0,
      following: 0,
      wishlistCount: 0,
      wishlist: [],
      isFollowing: u.isFollowing,
      followStatus: u.followStatus,
      incomingFollowStatus: u.incomingFollowStatus,
      isMutualFollow: u.isMutualFollow,
    });
    if (created) {
      notify.success(`${u.name} به مخاطبین اضافه شد`);
    }
  } finally {
    busyUsers.value[u.id] = false;
  }
}

// Update / Delete / Row menu
const openMenuKey = ref<string | null>(null);

function toggleRowMenu(key: string) {
  openMenuKey.value = openMenuKey.value === key ? null : key;
}

function handleDocumentPointerDown(event: PointerEvent) {
  if (!openMenuKey.value) return;
  const target = event.target as HTMLElement | null;
  if (!target?.closest('[data-contact-menu]')) {
    openMenuKey.value = null;
  }
}

function handleDocumentKeyDown(event: KeyboardEvent) {
  if (event.key === 'Escape' && openMenuKey.value) {
    openMenuKey.value = null;
  }
}

const sheetContact = ref<Contact | null>(null);
const sheetMode = ref<'edit' | 'delete'>('edit');
const openSheet = (c: Contact, m: 'edit' | 'delete') => {
  openMenuKey.value = null;
  sheetContact.value = c;
  sheetMode.value = m;
};
const closeSheet = () => (sheetContact.value = null);

async function onSave(name: string) {
  if (!sheetContact.value) return;
  await updateContact(sheetContact.value.id, { name });
  closeSheet();
}
async function onDelete() {
  if (!sheetContact.value) return;
  await removeContact(sheetContact.value.id);
  closeSheet();
}
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-secondary pb-28 pt-6"
  >
    <div class="mx-auto w-full max-w-2xl px-3 sm:px-6">
      <div class="flex items-center justify-between px-1 sm:px-0">
        <h1 class="text-xl sm:text-2xl font-bold text-primary-700">مخاطبین</h1>
        <span class="text-xs sm:text-sm font-medium text-primary-400">
          {{ contacts.length.toLocaleString('fa-IR') }} مخاطب
        </span>
      </div>

      <!-- Search -->
      <div class="relative mt-4">
        <IconSearch
          class="pointer-events-none absolute right-4 top-1/2 h-5 w-5 -translate-y-1/2 text-primary-350"
        />
        <input
          v-model="query"
          type="search"
          placeholder="جستجوی نام مخاطب یا نام کاربری دقیق"
          class="w-full rounded-full border border-box-300 bg-box-primary py-3 pl-10 pr-11 text-sm text-primary-700 outline-none transition focus:border-accent-500 focus:ring-1 focus:ring-accent-500 shadow-sm"
        />
        <button
          v-if="query"
          type="button"
          class="absolute left-3 top-1/2 flex h-6 w-6 -translate-y-1/2 items-center justify-center rounded-full text-primary-400 hover:text-primary-600"
          aria-label="پاک کردن"
          @click="query = ''"
        >
          <IconClose class="h-4 w-4" />
        </button>
      </div>

      <!-- مخاطبین من -->
      <section class="mt-6">
        <h2 v-if="query || extraFollowing.length" class="mb-2 px-1 text-xs font-semibold text-primary-350 sm:px-0">
          مخاطبین شما
        </h2>

        <ul v-if="filteredContacts.length" class="flex flex-col gap-1">
          <li
            v-for="c in filteredContacts"
            :key="c.id"
            class="flex flex-nowrap items-center justify-between gap-2 rounded-2xl px-2 py-2.5 sm:px-3 transition hover:bg-box-primary hover:shadow-sm"
          >
            <NuxtLink
              :to="`/users/${c.userId}`"
              class="flex min-w-0 flex-1 items-center gap-2.5 sm:gap-3"
            >
              <img
                :src="c.avatar"
                alt=""
                class="h-10 w-10 sm:h-11 sm:w-11 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
              />
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-700">
                  {{ c.name }}
                </p>
                <p
                  class="truncate text-xs text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  {{ c.username }}
                </p>
              </div>
            </NuxtLink>

            <div class="flex flex-shrink-0 flex-nowrap items-center gap-1 sm:gap-1.5">
              <template v-if="c.incomingFollowStatus === 'pending'">
                <button
                  type="button"
                  :disabled="busyUsers[c.userId]"
                  class="flex h-7 w-7 items-center justify-center rounded-full bg-accent-500 text-white transition hover:bg-accent-600 active:scale-90 disabled:opacity-50"
                  aria-label="تایید درخواست"
                  title="تایید"
                  @click="handleRespondIncoming(c.userId, c.name, true)"
                >
                  <IconCheck class="h-3.5 w-3.5" />
                </button>
                <button
                  type="button"
                  :disabled="busyUsers[c.userId]"
                  class="flex h-7 w-7 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-50"
                  aria-label="رد درخواست"
                  title="رد"
                  @click="handleRespondIncoming(c.userId, c.name, false)"
                >
                  <IconClose class="h-3.5 w-3.5" />
                </button>
              </template>

              <button
                type="button"
                :disabled="busyUsers[c.userId]"
                class="whitespace-nowrap rounded-full px-2.5 sm:px-3 py-1.5 text-[11px] font-semibold transition active:scale-95 disabled:opacity-50"
                :class="getFollowStateClass(c)"
                @click="handleFollowClick(c.userId, c.name, c)"
              >
                {{ getFollowStateLabel(c) }}
              </button>

              <div class="relative flex-shrink-0" data-contact-menu>
                <button
                  type="button"
                  class="flex h-8 w-8 items-center justify-center rounded-full text-primary-500 transition hover:bg-box-secondary active:scale-95"
                  aria-label="گزینه‌های مخاطب"
                  aria-haspopup="menu"
                  :aria-expanded="openMenuKey === `contact:${c.id}`"
                  @click.stop="toggleRowMenu(`contact:${c.id}`)"
                >
                  <IconDots class="h-4 w-4 sm:h-5 sm:w-5" />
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
                    v-if="openMenuKey === `contact:${c.id}`"
                    role="menu"
                    class="absolute left-0 top-full z-30 mt-1.5 w-44 origin-top-left overflow-hidden rounded-2xl border border-box-300 bg-box-primary p-1.5 shadow-xl"
                  >
                    <button
                      type="button"
                      role="menuitem"
                      class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-primary-700 transition hover:bg-box-secondary"
                      @click="openSheet(c, 'edit')"
                    >
                      <IconPencil class="h-4 w-4 text-primary-400" />
                      <span>ویرایش نام</span>
                    </button>

                    <button
                      type="button"
                      role="menuitem"
                      class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-red-600 transition hover:bg-red-500/10"
                      @click="openSheet(c, 'delete')"
                    >
                      <IconTrash class="h-4 w-4" />
                      <span>حذف مخاطب</span>
                    </button>
                  </div>
                </Transition>
              </div>
            </div>
          </li>
        </ul>

        <p v-else-if="!query && !extraFollowing.length" class="mt-10 rounded-2xl bg-box-primary p-8 text-center text-sm text-primary-350 shadow-sm">
          هنوز مخاطبی ندارید. نام کاربری دقیق دوستتان را جستجو کنید و اضافه‌اش کنید.
        </p>
        <p v-else-if="query" class="py-6 text-center text-xs text-primary-350">
          بین مخاطبین شما نبود.
        </p>
      </section>

      <!-- افرادی که دنبال می‌کنید (خارج از دفترچه مخاطبین) -->
      <section v-if="extraFollowing.length" class="mt-6 border-t border-box-300/60 pt-4">
        <h2 class="mb-2 px-1 text-xs font-semibold text-primary-350 sm:px-0">
          افرادی که دنبال می‌کنید
        </h2>

        <ul class="flex flex-col gap-1">
          <li
            v-for="u in extraFollowing"
            :key="u.id"
            class="flex flex-nowrap items-center justify-between gap-2 rounded-2xl px-2 py-2.5 sm:px-3 transition hover:bg-box-primary hover:shadow-sm"
          >
            <NuxtLink
              :to="`/users/${u.id}`"
              class="flex min-w-0 flex-1 items-center gap-2.5 sm:gap-3"
            >
              <img
                :src="u.avatar"
                alt=""
                class="h-10 w-10 sm:h-11 sm:w-11 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
              />
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-700">
                  {{ u.name }}
                </p>
                <p
                  class="truncate text-xs text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  {{ u.username }}
                </p>
              </div>
            </NuxtLink>

            <div class="flex flex-shrink-0 flex-nowrap items-center gap-1 sm:gap-1.5">
              <button
                type="button"
                :disabled="busyUsers[u.id]"
                class="whitespace-nowrap rounded-full px-2.5 sm:px-3 py-1.5 text-[11px] font-semibold transition active:scale-95 disabled:opacity-50"
                :class="getFollowStateClass(u)"
                @click="handleFollowClick(u.id, u.name, u)"
              >
                {{ getFollowStateLabel(u) }}
              </button>
              <button
                type="button"
                :disabled="busyUsers[u.id]"
                class="flex h-8 flex-shrink-0 items-center gap-1 whitespace-nowrap rounded-full border border-box-300 bg-box-primary px-2.5 text-[11px] font-medium text-primary-600 transition hover:bg-box-secondary active:scale-95 disabled:opacity-50"
                title="ذخیره در مخاطبین"
                @click="handleSaveFollowerAsContact(u)"
              >
                <IconPlus class="h-3.5 w-3.5" />
                مخاطب
              </button>
            </div>
          </li>
        </ul>
      </section>

      <!-- سایر کاربران چیکادو -->
      <section v-if="norm(query).length >= 2" class="mt-6 border-t border-box-300/60 pt-4">
        <h2 class="mb-2 px-1 text-xs font-semibold text-primary-350 sm:px-0">
          کاربران چیکادو
        </h2>

        <p v-if="searching" class="py-4 text-center text-xs text-primary-350">
          در حال جستجو…
        </p>

        <ul v-else-if="otherUsers.length" class="flex flex-col gap-1">
          <li
            v-for="{ user: u, contact: c } in otherUsers"
            :key="u.id"
            class="flex flex-nowrap items-center justify-between gap-2 rounded-2xl px-2 py-2.5 sm:px-3 transition hover:bg-box-primary hover:shadow-sm"
          >
            <NuxtLink
              :to="`/users/${u.id}`"
              class="flex min-w-0 flex-1 items-center gap-2.5 sm:gap-3"
            >
              <img
                :src="u.avatar"
                alt=""
                class="h-10 w-10 sm:h-11 sm:w-11 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
              />
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-700">
                  {{ u.name }}
                </p>
                <p
                  class="truncate text-xs text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  {{ u.username }}
                </p>
              </div>
            </NuxtLink>

            <div class="flex flex-shrink-0 flex-nowrap items-center gap-1 sm:gap-1.5">
              <template v-if="u.incomingFollowStatus === 'pending'">
                <button
                  type="button"
                  :disabled="busyUsers[u.id]"
                  class="flex h-7 w-7 items-center justify-center rounded-full bg-accent-500 text-white transition hover:bg-accent-600 active:scale-90 disabled:opacity-50"
                  aria-label="تایید درخواست"
                  title="تایید"
                  @click="handleRespondIncoming(u.id, u.name, true)"
                >
                  <IconCheck class="h-3.5 w-3.5" />
                </button>
                <button
                  type="button"
                  :disabled="busyUsers[u.id]"
                  class="flex h-7 w-7 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-50"
                  aria-label="رد درخواست"
                  title="رد"
                  @click="handleRespondIncoming(u.id, u.name, false)"
                >
                  <IconClose class="h-3.5 w-3.5" />
                </button>
              </template>

              <button
                type="button"
                :disabled="busyUsers[u.id]"
                class="whitespace-nowrap rounded-full px-2.5 sm:px-3 py-1.5 text-[11px] font-semibold transition active:scale-95 disabled:opacity-50"
                :class="getFollowStateClass(u)"
                @click="handleFollowClick(u.id, u.name, u)"
              >
                {{ getFollowStateLabel(u) }}
              </button>

              <div v-if="c" class="relative flex-shrink-0" data-contact-menu>
                <button
                  type="button"
                  class="flex h-8 w-8 items-center justify-center rounded-full text-primary-500 transition hover:bg-box-secondary active:scale-95"
                  aria-label="گزینه‌های مخاطب"
                  aria-haspopup="menu"
                  :aria-expanded="openMenuKey === `search:${c.id}`"
                  @click.stop="toggleRowMenu(`search:${c.id}`)"
                >
                  <IconDots class="h-4 w-4 sm:h-5 sm:w-5" />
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
                    v-if="openMenuKey === `search:${c.id}`"
                    role="menu"
                    class="absolute left-0 top-full z-30 mt-1.5 w-44 origin-top-left overflow-hidden rounded-2xl border border-box-300 bg-box-primary p-1.5 shadow-xl"
                  >
                    <button
                      type="button"
                      role="menuitem"
                      class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-primary-700 transition hover:bg-box-secondary"
                      @click="openSheet(c, 'edit')"
                    >
                      <IconPencil class="h-4 w-4 text-primary-400" />
                      <span>ویرایش نام</span>
                    </button>

                    <button
                      type="button"
                      role="menuitem"
                      class="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-right text-xs font-medium text-red-600 transition hover:bg-red-500/10"
                      @click="openSheet(c, 'delete')"
                    >
                      <IconTrash class="h-4 w-4" />
                      <span>حذف مخاطب</span>
                    </button>
                  </div>
                </Transition>
              </div>
              <button
                v-else
                type="button"
                :disabled="busyUsers[u.id]"
                class="flex h-8 flex-shrink-0 items-center gap-1 whitespace-nowrap rounded-full bg-black px-2.5 sm:px-3 text-[11px] font-medium text-white transition active:scale-95 hover:bg-neutral-800 disabled:opacity-50"
                @click="handleAddAndFollow(u)"
              >
                <IconPlus class="h-3.5 w-3.5" /> افزودن
              </button>
            </div>
          </li>
        </ul>

        <p v-else class="py-6 text-center text-xs text-primary-350">
          کاربری با این نام کاربری پیدا نشد.
        </p>
      </section>

      <!-- مخاطبین دفتر تلفن گوشی -->
      <PhoneBookSection
        :owner-id="currentUserId"
        :search-query="query"
        :busy-users="busyUsers"
        :is-contact-saved="isContact"
        @follow-click="handleFollowClick"
        @respond-incoming="handleRespondIncoming"
        @save-contact="handleSaveMatchedPhoneContact"
      />
    </div>

    <ContactSheet
      :contact="sheetContact"
      :mode="sheetMode"
      @close="closeSheet"
      @save="onSave"
      @confirm-delete="onDelete"
    />

    <ConfirmDialog
      :open="Boolean(pendingUnfollow)"
      :title="pendingUnfollow?.status === 'pending' ? 'لغو درخواست دنبال کردن' : 'لغو دنبال کردن'"
      :message="
        pendingUnfollow?.status === 'pending'
          ? `آیا مطمئن هستید که می‌خواهید درخواست دنبال کردن ${pendingUnfollow?.name} را لغو کنید؟`
          : `آیا مطمئن هستید که می‌خواهید دنبال کردن ${pendingUnfollow?.name} را متوقف کنید؟`
      "
      :confirm-text="pendingUnfollow?.status === 'pending' ? 'بله، لغو شود' : 'بله، لغو دنبال کردن'"
      cancel-text="انصراف"
      @confirm="confirmUnfollow"
      @cancel="pendingUnfollow = null"
    />

    <BottomNav />
  </div>
</template>
