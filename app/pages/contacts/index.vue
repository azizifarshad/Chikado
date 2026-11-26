<script lang="ts" setup>
import IconSearch from '~icons/mdi/magnify';
import IconClose from '~icons/mdi/close';
import IconPlus from '~icons/mdi/plus';
import IconPencil from '~icons/mdi/pencil-outline';
import IconTrash from '~icons/mdi/trash-can-outline';
import IconCheck from '~icons/mdi/check';
import ContactSheet from '~/components/contacts/ContactSheet.vue';
import type { Contact, ProfileUser } from '~~/shared/types';

const { contacts, isContact, addContact, updateContact, removeContact, fetchContacts } =
  useContacts();
const { searchUsers, currentUserId } = useUsers();

// Server-side hydration for contacts
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: initialContacts } = await useFetch<Contact[]>('/api/v1/contacts', {
  credentials: 'include',
  headers,
});
if (initialContacts.value && contacts.value.length === 0) {
  contacts.value = initialContacts.value;
}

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
    // جواب قدیمی را نادیده بگیر
    if (q === query.value) {
      remoteResults.value = res.filter((u) => u.id !== currentUserId.value);
      searching.value = false;
    }
  }, 300);
});

// نتایج سراسری را همراه وضعیت «اضافه شده» نشان بده
const otherUsers = computed(() =>
  remoteResults.value.map((u) => ({ user: u, added: isContact(u.id) }))
);

// Update / Delete
const sheetContact = ref<Contact | null>(null);
const sheetMode = ref<'edit' | 'delete'>('edit');
const openSheet = (c: Contact, m: 'edit' | 'delete') => {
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

const iconBtn =
  'flex h-9 w-9 items-center justify-center rounded-full text-primary-400 transition active:scale-90 hover:bg-box-secondary hover:text-primary-600';
</script>

<template>
  <div
    class="flex min-h-screen flex-col bg-background-secondary pb-28 pt-6"
  >
    <div class="mx-auto w-full max-w-2xl px-4 sm:px-6">
      <div class="flex items-center justify-between">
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
          placeholder="جستجوی نام یا آیدی کاربر"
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
        <h2 v-if="query" class="mb-2 text-xs font-semibold text-primary-350">
          مخاطبین شما
        </h2>

        <ul v-if="filteredContacts.length" class="flex flex-col gap-1">
          <li
            v-for="c in filteredContacts"
            :key="c.id"
            class="flex items-center justify-between gap-2 rounded-2xl p-2.5 transition hover:bg-box-primary hover:shadow-sm"
          >
            <NuxtLink
              :to="`/users/${c.userId}`"
              class="flex min-w-0 flex-1 items-center gap-3"
            >
              <img
                :src="c.avatar"
                alt=""
                class="h-12 w-12 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
              />
              <div class="min-w-0">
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

            <div class="flex items-center gap-1">
              <button
                type="button"
                :class="iconBtn"
                aria-label="ویرایش"
                @click="openSheet(c, 'edit')"
              >
                <IconPencil class="h-4 w-4" />
              </button>
              <button
                type="button"
                :class="iconBtn"
                aria-label="حذف"
                @click="openSheet(c, 'delete')"
              >
                <IconTrash class="h-4 w-4 text-red-500" />
              </button>
            </div>
          </li>
        </ul>

        <p v-else-if="!query" class="mt-10 rounded-2xl bg-box-primary p-8 text-center text-sm text-primary-350 shadow-sm">
          هنوز مخاطبی ندارید. نام یا آیدی دوستتان را جستجو کنید و اضافه‌اش کنید.
        </p>
        <p v-else class="py-6 text-center text-xs text-primary-350">
          بین مخاطبین شما نبود.
        </p>
      </section>

      <!-- سایر کاربران چیکادو -->
      <section v-if="norm(query).length >= 2" class="mt-6 border-t border-box-300/60 pt-4">
        <h2 class="mb-2 text-xs font-semibold text-primary-350">
          کاربران چیکادو
        </h2>

        <p v-if="searching" class="py-4 text-center text-xs text-primary-350">
          در حال جستجو…
        </p>

        <ul v-else-if="otherUsers.length" class="flex flex-col gap-1">
          <li
            v-for="{ user: u, added } in otherUsers"
            :key="u.id"
            class="flex items-center justify-between gap-2 rounded-2xl p-2.5 transition hover:bg-box-primary hover:shadow-sm"
          >
            <NuxtLink
              :to="`/users/${u.id}`"
              class="flex min-w-0 flex-1 items-center gap-3"
            >
              <img
                :src="u.avatar"
                alt=""
                class="h-12 w-12 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover"
              />
              <div class="min-w-0">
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

            <span
              v-if="added"
              class="flex items-center gap-1 rounded-full bg-box-secondary px-3 py-1.5 text-xs text-primary-400"
            >
              <IconCheck class="h-4 w-4 text-green-600" /> اضافه شده
            </span>
            <button
              v-else
              type="button"
              class="flex h-9 items-center gap-1 rounded-full bg-black px-4 text-xs font-medium text-white transition active:scale-95 hover:bg-neutral-800"
              @click="addContact(u)"
            >
              <IconPlus class="h-4 w-4" /> افزودن
            </button>
          </li>
        </ul>

        <p v-else class="py-6 text-center text-xs text-primary-350">
          کاربری با این مشخصات پیدا نشد.
        </p>
      </section>
    </div>

    <ContactSheet
      :contact="sheetContact"
      :mode="sheetMode"
      @close="closeSheet"
      @save="onSave"
      @confirm-delete="onDelete"
    />

    <BottomNav />
  </div>
</template>
