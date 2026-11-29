<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCamera from '~icons/mdi/camera-outline';
import IconTrash from '~icons/mdi/delete-outline';
import type { ProfileResponse, UserGender } from '~~/shared/types';
import { normalizeUsername, validateInstagramUsername } from '~/utils/username';

const goBack = useGoBack('/');
const notify = useNotify();

const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: profile } = await useFetch<ProfileResponse>('/api/v1/profile', {
  credentials: 'include',
  headers,
});

const name = ref(profile.value?.user.name ?? '');
const username = ref(profile.value?.user.username ?? '');
const bio = ref(profile.value?.user.bio ?? '');
const birthDate = ref(profile.value?.user.birthDate ?? '');
const gender = ref<UserGender>(profile.value?.user.gender ?? 'prefer_not_to_say');
const avatarPreview = ref(profile.value?.user.avatar ?? '');
const coverPreview = ref(profile.value?.user.cover ?? '');
const mediaBusy = ref<'avatar' | 'cover' | null>(null);
const isSaving = ref(false);
const errorMessage = ref('');
const submitAttempted = ref(false);

const hasCustomAvatar = computed(() => avatarPreview.value.startsWith('/uploads/'));
const hasCustomCover = computed(() => coverPreview.value.startsWith('/uploads/'));

async function handleSave() {
  submitAttempted.value = true;
  if (isSaving.value) return;

  if (!name.value.trim()) {
    errorMessage.value = 'نام نمایشی نمی‌تواند خالی باشد.';
    return;
  }

  const usernameErr = validateInstagramUsername(username.value);
  if (usernameErr) {
    errorMessage.value = usernameErr;
    return;
  }

  errorMessage.value = '';
  isSaving.value = true;
  try {
    await $fetch('/api/v1/profile', {
      method: 'PATCH',
      body: {
        name: name.value.trim(),
        username: normalizeUsername(username.value),
        bio: bio.value,
        birthDate: birthDate.value || null,
        gender: gender.value,
      },
      credentials: 'include',
    });
    await useAuth().fetchMe();
    await refreshNuxtData();
    notify.success('پروفایل با موفقیت به‌روزرسانی شد');
    await navigateTo('/', { replace: true });
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    const msg = fetchErr?.data?.message || 'خطا در ذخیره تغییرات پروفایل';
    errorMessage.value = msg;
    notify.error(msg);
  } finally {
    isSaving.value = false;
  }
}

async function handleUpload(type: 'avatar' | 'cover', event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = '';
  if (!file || mediaBusy.value) return;

  const formData = new FormData();
  formData.append('file', file);
  mediaBusy.value = type;

  try {
    const res = await $fetch<{ url: string }>(`/api/v1/profile/${type}`, {
      method: 'POST',
      body: formData,
      credentials: 'include',
    });
    if (type === 'avatar') avatarPreview.value = res.url;
    else coverPreview.value = res.url;
    await useAuth().fetchMe();
    await refreshNuxtData();
    notify.success(type === 'avatar' ? 'تصویر پروفایل تغییر یافت' : 'تصویر کاور تغییر یافت');
  } catch {
    notify.error('آپلود تصویر ناموفق بود');
  } finally {
    mediaBusy.value = null;
  }
}

async function handleResetMedia(type: 'avatar' | 'cover') {
  if (mediaBusy.value) return;
  mediaBusy.value = type;

  try {
    const res = await $fetch<{ url: string }>(`/api/v1/profile/${type}`, {
      method: 'DELETE',
      credentials: 'include',
    });
    if (type === 'avatar') avatarPreview.value = res.url;
    else coverPreview.value = res.url;
    await useAuth().fetchMe();
    await refreshNuxtData();
    notify.success(
      type === 'avatar'
        ? 'تصویر پروفایل حذف و به حالت پیش‌فرض برگشت'
        : 'تصویر کاور حذف و به حالت پیش‌فرض برگشت'
    );
  } catch {
    notify.error('حذف تصویر ناموفق بود');
  } finally {
    mediaBusy.value = null;
  }
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-24 pt-6">
    <div class="mx-auto w-full max-w-xl px-4 sm:px-6">
      <header class="flex items-center justify-between pb-4">
        <button
          type="button"
          class="flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90"
          aria-label="بازگشت"
          @click="goBack"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>
        <h1 class="text-lg font-bold text-primary-700">ویرایش پروفایل</h1>
        <div class="w-10"></div>
      </header>

      <div class="rounded-3xl border border-box-300 bg-box-primary p-6 shadow-sm flex flex-col gap-5">
        <!-- پیش‌نمایش و مدیریت کاور و آواتار -->
        <div class="flex flex-col gap-4">
          <div class="relative h-28 w-full overflow-hidden rounded-2xl bg-box-secondary border border-box-300/60">
            <img
              v-if="coverPreview"
              :src="coverPreview"
              alt="پیش‌نمایش کاور"
              class="h-full w-full object-cover"
            />
            <div class="absolute inset-x-2.5 bottom-2.5 flex flex-wrap items-center justify-end gap-2">
              <label
                class="inline-flex cursor-pointer items-center gap-1.5 rounded-full bg-black/60 px-3 py-1.5 text-xs font-medium text-white backdrop-blur-md transition hover:bg-black/75"
                :class="{ 'pointer-events-none opacity-60': mediaBusy !== null }"
              >
                <IconCamera class="h-3.5 w-3.5" />
                تغییر کاور
                <input
                  type="file"
                  accept="image/*"
                  class="hidden"
                  :disabled="mediaBusy !== null"
                  @change="(e) => handleUpload('cover', e)"
                />
              </label>

              <button
                v-if="hasCustomCover"
                type="button"
                :disabled="mediaBusy !== null"
                class="inline-flex items-center gap-1 rounded-full bg-red-600/85 px-3 py-1.5 text-xs font-medium text-white backdrop-blur-md transition hover:bg-red-600 active:scale-95 disabled:opacity-60"
                @click="handleResetMedia('cover')"
              >
                <IconTrash class="h-3.5 w-3.5" />
                حذف کاور
              </button>
            </div>
          </div>

          <div class="flex flex-wrap items-center gap-4">
            <img
              v-if="avatarPreview"
              :src="avatarPreview"
              alt="پیش‌نمایش تصویر پروفایل"
              class="h-16 w-16 flex-shrink-0 rounded-full border-2 border-box-300 bg-box-secondary object-cover shadow-sm"
            />

            <div class="flex flex-wrap items-center gap-2">
              <label
                class="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary px-4 py-2 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary"
                :class="{ 'pointer-events-none opacity-60': mediaBusy !== null }"
              >
                <IconCamera class="h-3.5 w-3.5" />
                تغییر آواتار
                <input
                  type="file"
                  accept="image/*"
                  class="hidden"
                  :disabled="mediaBusy !== null"
                  @change="(e) => handleUpload('avatar', e)"
                />
              </label>

              <button
                v-if="hasCustomAvatar"
                type="button"
                :disabled="mediaBusy !== null"
                class="inline-flex items-center gap-1 rounded-full border border-red-500/40 bg-red-500/10 px-3.5 py-2 text-xs font-medium text-red-500 transition hover:bg-red-500/15 active:scale-95 disabled:opacity-60"
                @click="handleResetMedia('avatar')"
              >
                <IconTrash class="h-3.5 w-3.5" />
                حذف آواتار
              </button>
            </div>
          </div>
        </div>

        <form class="flex flex-col gap-4" novalidate @submit.prevent="handleSave">
          <div class="flex flex-col gap-1.5">
            <label for="name" class="text-sm font-medium text-primary-400">نام نمایشی</label>
            <input
              id="name"
              v-model="name"
              type="text"
              placeholder="نامی که در پروفایل نمایش داده می‌شود"
              required
              class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none focus:border-accent-500"
            />
          </div>

          <div class="flex flex-col gap-1.5">
            <label for="username" class="text-sm font-medium text-primary-400">نام کاربری</label>
            <UsernameInput
              id="username"
              v-model="username"
              :force-validate="submitAttempted"
              required
            />
          </div>

          <div class="flex flex-col gap-1.5">
            <label for="birthDate" class="text-sm font-medium text-primary-400">تاریخ تولد</label>
            <JalaliDateField
              id="birthDate"
              v-model="birthDate"
              placeholder="انتخاب تاریخ تولد"
            />
          </div>

          <div class="flex flex-col gap-1.5">
            <label for="gender" class="text-sm font-medium text-primary-400">جنسیت</label>
            <GenderSelector id="gender" v-model="gender" />
          </div>

          <div class="flex flex-col gap-1.5">
            <label for="bio" class="text-sm font-medium text-primary-400">بیوگرافی</label>
            <textarea
              id="bio"
              v-model="bio"
              rows="3"
              class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none focus:border-accent-500"
            />
          </div>

          <p v-if="errorMessage" class="text-xs text-red-500 text-center">
            {{ errorMessage }}
          </p>

          <button
            type="submit"
            :disabled="isSaving"
            class="w-full rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition hover:bg-accent-600 active:scale-95 disabled:opacity-60"
          >
            {{ isSaving ? 'در حال ذخیره...' : 'ذخیره تغییرات' }}
          </button>
        </form>
      </div>
    </div>
  </div>
</template>
