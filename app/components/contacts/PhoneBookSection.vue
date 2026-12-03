<script lang="ts" setup>
import IconCheck from '~icons/mdi/check';
import IconClose from '~icons/mdi/close';
import IconContacts from '~icons/mdi/contacts-outline';
import IconInvite from '~icons/mdi/message-text-outline';
import IconPlus from '~icons/mdi/plus';
import IconRefresh from '~icons/mdi/refresh';
import type {
  FollowRelationStatus,
  MatchPhoneEntryInput,
  MatchedPhoneUser,
} from '~~/shared/types';
import {
  buildInviteSmsUrl,
  parseVcfContacts,
  pickDeviceContacts,
  sanitizeDialablePhone,
  supportsContactPicker,
} from '~/utils/phoneContacts';

const props = defineProps<{
  ownerId: string;
  searchQuery?: string;
  busyUsers: Record<string, boolean>;
  isContactSaved: (userId: string) => boolean;
}>();

const emit = defineEmits<{
  'follow-click': [
    userId: string,
    name: string,
    item: { followStatus?: FollowRelationStatus; isFollowing?: boolean }
  ];
  'respond-incoming': [userId: string, name: string, accept: boolean];
  'save-contact': [user: MatchedPhoneUser];
}>();

const {
  phoneBookContacts,
  phoneAccessGranted,
  matchPhoneContacts,
} = useContacts();
const notify = useNotify();

const syncing = ref(false);
const hasNativePicker = ref(false);
const showBrowserFallbackHint = ref(false);
const vcfInput = ref<HTMLInputElement | null>(null);

const storageKey = computed(() =>
  props.ownerId ? `chikado_phone_contacts_v1_${props.ownerId}` : ''
);

interface StoredPhoneBook {
  granted: boolean;
  entries: MatchPhoneEntryInput[];
}

function readStoredPhoneBook(): StoredPhoneBook | null {
  if (!import.meta.client || !storageKey.value) return null;
  try {
    const raw = window.localStorage.getItem(storageKey.value);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as StoredPhoneBook;
    if (parsed && parsed.granted && Array.isArray(parsed.entries)) {
      return parsed;
    }
  } catch {
    // Ignore corrupted storage.
  }
  return null;
}

function writeStoredPhoneBook(entries: MatchPhoneEntryInput[]) {
  if (!import.meta.client || !storageKey.value) return;
  try {
    const payload: StoredPhoneBook = { granted: true, entries };
    window.localStorage.setItem(storageKey.value, JSON.stringify(payload));
  } catch {
    // Ignore storage quota errors.
  }
}

function clearStoredPhoneBook() {
  if (import.meta.client && storageKey.value) {
    try {
      window.localStorage.removeItem(storageKey.value);
    } catch {
      // Ignore storage errors.
    }
  }
  phoneAccessGranted.value = false;
  phoneBookContacts.value = [];
  showBrowserFallbackHint.value = false;
}

async function syncRawEntries(rawEntries: MatchPhoneEntryInput[]) {
  syncing.value = true;
  try {
    await matchPhoneContacts(rawEntries);
    phoneAccessGranted.value = true;
    showBrowserFallbackHint.value = false;
    writeStoredPhoneBook(rawEntries);
  } catch {
    notify.error('بررسی مخاطبین دفتر تلفن انجام نشد');
  } finally {
    syncing.value = false;
  }
}

async function handleGrantAccess() {
  if (syncing.value) return;

  if (supportsContactPicker()) {
    try {
      const picked = await pickDeviceContacts();
      if (!picked || picked.length === 0) {
        return;
      }
      const mergedMap = new Map<string, MatchPhoneEntryInput>();
      for (const existing of phoneBookContacts.value) {
        const key = sanitizeDialablePhone(existing.phoneNumber) || existing.phoneNumber;
        mergedMap.set(key, {
          name: existing.contactName,
          phoneNumber: existing.phoneNumber,
        });
      }
      for (const entry of picked) {
        const key = sanitizeDialablePhone(entry.phoneNumber) || entry.phoneNumber;
        mergedMap.set(key, entry);
      }
      await syncRawEntries(Array.from(mergedMap.values()));
      notify.success('دفتر تلفن همگام‌سازی شد');
      return;
    } catch (err) {
      if ((err as { name?: string })?.name === 'AbortError') {
        return;
      }
    }
  }

  // Fallback for browsers without Web Contact Picker API (e.g., iOS Safari / desktop).
  showBrowserFallbackHint.value = true;
  vcfInput.value?.click();
}

async function handleVcfSelected(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = '';
  if (!file) return;

  try {
    const text = await file.text();
    const parsed = parseVcfContacts(text);
    if (!parsed.length) {
      notify.error('شماره معتبری در فایل مخاطبین یافت نشد');
      return;
    }
    await syncRawEntries(parsed);
    notify.success('مخاطبین با موفقیت بارگذاری شدند');
  } catch {
    notify.error('خواندن فایل مخاطبین ناموفق بود');
  }
}

const filteredPhoneContacts = computed(() => {
  const q = (props.searchQuery ?? '').trim().toLowerCase().replace(/^@/, '');
  if (!q) return phoneBookContacts.value;
  return phoneBookContacts.value.filter((item) => {
    if (item.contactName.toLowerCase().includes(q)) return true;
    if (item.phoneNumber.toLowerCase().includes(q)) return true;
    const reg = item.registeredUser;
    return reg
      ? reg.name.toLowerCase().includes(q) || reg.username.toLowerCase().includes(q)
      : false;
  });
});

function loadStoredIfAvailable() {
  const stored = readStoredPhoneBook();
  if (!stored) return;
  phoneAccessGranted.value = true;
  if (stored.entries.length > 0 && phoneBookContacts.value.length === 0) {
    void matchPhoneContacts(stored.entries).catch(() => {});
  }
}

watch(
  () => props.ownerId,
  (id) => {
    if (import.meta.client && id) {
      loadStoredIfAvailable();
    }
  }
);

onMounted(() => {
  hasNativePicker.value = supportsContactPicker();
  if (props.ownerId) {
    loadStoredIfAvailable();
  }
});
</script>

<template>
  <section class="mt-6 border-t border-box-300/60 pt-5">
    <input
      ref="vcfInput"
      type="file"
      accept=".vcf,text/vcard,text/x-vcard"
      class="hidden"
      @change="handleVcfSelected"
    />

    <div class="mb-3 flex items-center justify-between gap-2 px-1 sm:px-0">
      <h2 class="text-xs font-semibold text-primary-350">
        مخاطبین دفتر تلفن گوشی
        <span v-if="phoneAccessGranted && phoneBookContacts.length" class="mr-1">
          ({{ phoneBookContacts.length.toLocaleString('fa-IR') }})
        </span>
      </h2>

      <div v-if="phoneAccessGranted" class="flex items-center gap-2">
        <button
          type="button"
          :disabled="syncing"
          class="flex cursor-pointer items-center gap-1 rounded-full border border-box-300 bg-box-primary px-2.5 py-1 text-[11px] font-medium text-primary-600 transition hover:bg-box-secondary active:scale-95 disabled:opacity-50"
          @click="handleGrantAccess"
        >
          <IconRefresh class="h-3.5 w-3.5" :class="syncing ? 'animate-spin' : ''" />
          به‌روزرسانی
        </button>
        <button
          type="button"
          class="cursor-pointer rounded-full px-2 py-1 text-[11px] text-primary-400 transition hover:text-red-500"
          @click="clearStoredPhoneBook"
        >
          لغو دسترسی
        </button>
      </div>
    </div>

    <!-- حالت بدون دسترسی -->
    <div
      v-if="!phoneAccessGranted"
      class="flex flex-col items-center gap-3 rounded-2xl border border-box-300 bg-box-primary p-5 text-center shadow-sm"
    >
      <div
        class="flex h-12 w-12 items-center justify-center rounded-full bg-accent-500/15 text-accent-500"
      >
        <IconContacts class="h-6 w-6" />
      </div>

      <p class="text-sm font-semibold text-primary-700">
        با اجازه شما برای این قسمت نیازمند دسترسی مخاطبین هستیم.
      </p>

      <p v-if="showBrowserFallbackHint" class="max-w-sm text-xs leading-6 text-primary-400">
        مرورگر این دستگاه دسترسی مستقیم وب به دفتر تلفن را پشتیبانی نمی‌کند؛ می‌توانید فایل مخاطبین گوشی
        (<span dir="ltr">.vcf</span>) را انتخاب کنید.
      </p>

      <div class="flex flex-wrap items-center justify-center gap-2">
        <button
          type="button"
          :disabled="syncing"
          class="flex cursor-pointer items-center gap-1.5 rounded-full bg-accent-500 px-5 py-2.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
          @click="handleGrantAccess"
        >
          <IconContacts class="h-4 w-4" />
          <span>{{
            syncing
              ? 'در حال بررسی...'
              : hasNativePicker
                ? 'اجازه دسترسی به مخاطبین'
                : 'انتخاب و همگام‌سازی مخاطبین'
          }}</span>
        </button>

        <button
          v-if="hasNativePicker"
          type="button"
          :disabled="syncing"
          class="cursor-pointer rounded-full border border-box-300 bg-box-secondary px-4 py-2.5 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
          @click="vcfInput?.click()"
        >
          وارد کردن فایل .vcf
        </button>
      </div>
    </div>

    <!-- لیست دفتر تلفن پس از دسترسی -->
    <div v-else>
      <div v-if="syncing && !phoneBookContacts.length" class="flex justify-center py-6">
        <div
          class="h-7 w-7 animate-spin rounded-full border-4 border-box-300 border-t-accent-500"
        />
      </div>

      <ul v-else-if="filteredPhoneContacts.length" class="flex flex-col gap-1">
        <li
          v-for="entry in filteredPhoneContacts"
          :key="`${entry.normalizedPhone || entry.phoneNumber}-${entry.contactName}`"
          class="flex flex-nowrap items-center justify-between gap-2 rounded-2xl px-2 py-2.5 transition hover:bg-box-primary hover:shadow-sm sm:px-3"
        >
          <!-- کاربر ثبت‌نام‌کرده در چیکادو -->
          <template v-if="entry.registeredUser">
            <NuxtLink
              :to="`/users/${entry.registeredUser.userId}`"
              class="flex min-w-0 flex-1 items-center gap-2.5 sm:gap-3"
            >
              <img
                :src="entry.registeredUser.avatar"
                alt=""
                class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 bg-box-secondary object-cover sm:h-11 sm:w-11"
              />
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-700">
                  {{ entry.registeredUser.name }}
                </p>
                <p
                  class="truncate text-xs text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  @{{ entry.registeredUser.username }}
                </p>
              </div>
            </NuxtLink>

            <div class="flex flex-shrink-0 flex-nowrap items-center gap-1 sm:gap-1.5">
              <template v-if="entry.registeredUser.incomingFollowStatus === 'pending'">
                <button
                  type="button"
                  :disabled="busyUsers[entry.registeredUser.userId]"
                  class="flex h-7 w-7 items-center justify-center rounded-full bg-accent-500 text-white transition hover:bg-accent-600 active:scale-90 disabled:opacity-50"
                  aria-label="تایید درخواست"
                  title="تایید"
                  @click="
                    emit('respond-incoming', entry.registeredUser.userId, entry.registeredUser.name, true)
                  "
                >
                  <IconCheck class="h-3.5 w-3.5" />
                </button>
                <button
                  type="button"
                  :disabled="busyUsers[entry.registeredUser.userId]"
                  class="flex h-7 w-7 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-50"
                  aria-label="رد درخواست"
                  title="رد"
                  @click="
                    emit('respond-incoming', entry.registeredUser.userId, entry.registeredUser.name, false)
                  "
                >
                  <IconClose class="h-3.5 w-3.5" />
                </button>
              </template>

              <button
                type="button"
                :disabled="busyUsers[entry.registeredUser.userId]"
                class="whitespace-nowrap rounded-full px-2.5 py-1.5 text-[11px] font-semibold transition active:scale-95 disabled:opacity-50 sm:px-3"
                :class="getFollowStateClass(entry.registeredUser)"
                @click="
                  emit(
                    'follow-click',
                    entry.registeredUser.userId,
                    entry.registeredUser.name,
                    entry.registeredUser
                  )
                "
              >
                {{ getFollowStateLabel(entry.registeredUser) }}
              </button>

              <button
                v-if="!isContactSaved(entry.registeredUser.userId)"
                type="button"
                :disabled="busyUsers[entry.registeredUser.userId]"
                class="flex h-8 flex-shrink-0 items-center gap-1 whitespace-nowrap rounded-full border border-box-300 bg-box-primary px-2.5 text-[11px] font-medium text-primary-600 transition hover:bg-box-secondary active:scale-95 disabled:opacity-50"
                title="ذخیره در مخاطبین"
                @click="emit('save-contact', entry.registeredUser)"
              >
                <IconPlus class="h-3.5 w-3.5" />
                مخاطب
              </button>
            </div>
          </template>

          <!-- کاربر ثبت‌نام‌نکرده -> دعوت با پیامک -->
          <template v-else>
            <div class="flex min-w-0 flex-1 items-center gap-2.5 sm:gap-3">
              <div
                class="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-sm font-bold text-primary-500 sm:h-11 sm:w-11"
              >
                {{ entry.contactName.slice(0, 1) }}
              </div>
              <div class="min-w-0 flex-1">
                <p class="truncate text-sm font-semibold text-primary-700">
                  {{ entry.contactName }}
                </p>
                <p
                  class="truncate text-xs text-primary-400"
                  dir="ltr"
                  style="text-align: right"
                >
                  {{ entry.phoneNumber }}
                </p>
              </div>
            </div>

            <a
              :href="buildInviteSmsUrl(entry.phoneNumber)"
              class="flex flex-shrink-0 items-center gap-1 whitespace-nowrap rounded-full border border-accent-400/50 bg-accent-500/10 px-3 py-1.5 text-[11px] font-semibold text-accent-500 transition hover:bg-accent-500 hover:text-white active:scale-95"
            >
              <IconInvite class="h-3.5 w-3.5" />
              <span>دعوت</span>
            </a>
          </template>
        </li>
      </ul>

      <p
        v-else
        class="rounded-2xl bg-box-primary p-5 text-center text-xs text-primary-350 shadow-sm"
      >
        {{ searchQuery ? 'مخاطبی با این نام در دفتر تلفن پیدا نشد.' : 'مخاطبی در دفتر تلفن انتخاب نشده است.' }}
      </p>
    </div>
  </section>
</template>
