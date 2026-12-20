<script lang="ts" setup>
import { onBeforeUnmount } from 'vue';
import IconChevronRight from '~icons/mdi/chevron-right';
import IconCamera from '~icons/mdi/camera-outline';
import IconTrash from '~icons/mdi/delete-outline';
import IconLogout from '~icons/mdi/logout';
import type { ProfileResponse, UserGender } from '~~/shared/types';
import { normalizeUsername, validateInstagramUsername } from '~/utils/username';
import {
  extractApiErrorMessage,
  IMAGE_FILE_ACCEPT,
  IMAGE_UPLOAD_TIMEOUT_MS,
  MAX_UPLOAD_IMAGE_BYTES,
  prepareImageFileForEditor,
  revokeObjectUrlSafely,
  validateRawImageForDirectUpload,
  type PreparedEditorImage,
} from '~/utils/imageEditor';

const goBack = useGoBack('/');
const notify = useNotify();

const { data: profile } = await useApiFetch<ProfileResponse>('/api/v1/profile');

const name = ref(profile.value?.user.name ?? '');
const username = ref(profile.value?.user.username ?? '');
const bio = ref(profile.value?.user.bio ?? '');
const birthDate = ref(profile.value?.user.birthDate ?? '');
const gender = ref<UserGender>(profile.value?.user.gender ?? 'prefer_not_to_say');
const avatarPreview = ref(profile.value?.user.avatar ?? '');
const coverPreview = ref(profile.value?.user.cover ?? '');
const mediaBusy = ref<'avatar' | 'cover' | null>(null);
const cropPreparing = ref<'avatar' | 'cover' | null>(null);
const cropSession = ref<(PreparedEditorImage & { mode: 'avatar' | 'cover' }) | null>(null);
const isSaving = ref(false);
const errorMessage = ref('');
const mediaError = ref('');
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
    await apiFetch('/api/v1/profile', {
      method: 'PATCH',
      body: {
        name: name.value.trim(),
        username: normalizeUsername(username.value),
        bio: bio.value,
        birthDate: birthDate.value || null,
        gender: gender.value,
      },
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

function closeCropSession() {
  if (cropSession.value?.ownsBlobUrl) {
    revokeObjectUrlSafely(cropSession.value.src);
  }
  cropSession.value = null;
}

async function handleFileSelect(type: 'avatar' | 'cover', event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = '';
  if (!file || mediaBusy.value || cropPreparing.value) return;

  cropPreparing.value = type;
  mediaError.value = '';
  try {
    const prepared = await prepareImageFileForEditor(file);
    closeCropSession();
    cropSession.value = {
      ...prepared,
      mode: type,
    };
  } catch (err: unknown) {
    const msg = extractApiErrorMessage(err, 'فایل انتخاب‌شده معتبر نیست.');
    mediaError.value = msg;
    notify.error(msg);
  } finally {
    cropPreparing.value = null;
  }
}

async function uploadMediaFile(type: 'avatar' | 'cover', file: File) {
  if (mediaBusy.value) return;
  if (file.size <= 0 || file.size > MAX_UPLOAD_IMAGE_BYTES) {
    const sizeMsg = 'حجم تصویر نباید بیشتر از ۱۰ مگابایت باشد.';
    mediaError.value = sizeMsg;
    notify.error(sizeMsg);
    return;
  }

  const formData = new FormData();
  formData.append('file', file);
  mediaBusy.value = type;
  mediaError.value = '';

  try {
    const res = await apiFetch<{ url: string }>(`/api/v1/profile/${type}`, {
      method: 'POST',
      body: formData,
      timeout: IMAGE_UPLOAD_TIMEOUT_MS,
    });
    if (type === 'avatar') {
      avatarPreview.value = res.url;
      const auth = useAuth();
      if (auth.user.value) {
        auth.user.value = { ...auth.user.value, avatar: res.url };
      }
    } else {
      coverPreview.value = res.url;
    }
    void refreshNuxtData();
    notify.success(type === 'avatar' ? 'تصویر پروفایل تغییر یافت' : 'تصویر کاور تغییر یافت');
  } catch (err: unknown) {
    const msg = extractApiErrorMessage(
      err,
      'آپلود تصویر انجام نشد؛ لطفاً اتصال اینترنت را بررسی کنید و دوباره تلاش کنید.'
    );
    mediaError.value = msg;
    notify.error(msg);
  } finally {
    mediaBusy.value = null;
  }
}

async function handleCropConfirm(file: File) {
  const activeSession = cropSession.value;
  if (!activeSession) return;
  const mode = activeSession.mode;
  closeCropSession();
  await uploadMediaFile(mode, file);
}

async function handleCropSkip() {
  const activeSession = cropSession.value;
  if (!activeSession) return;

  const directErr = validateRawImageForDirectUpload(activeSession.originalFile);
  if (directErr) {
    notify.error(directErr);
    return;
  }

  const mode = activeSession.mode;
  const originalFile = activeSession.originalFile;
  closeCropSession();
  await uploadMediaFile(mode, originalFile);
}

async function handleResetMedia(type: 'avatar' | 'cover') {
  if (mediaBusy.value || cropPreparing.value) return;
  mediaBusy.value = type;

  try {
    const res = await apiFetch<{ url: string }>(`/api/v1/profile/${type}`, {
      method: 'DELETE',
    });
    if (type === 'avatar') {
      avatarPreview.value = res.url;
      const auth = useAuth();
      if (auth.user.value) {
        auth.user.value = { ...auth.user.value, avatar: res.url };
      }
    } else {
      coverPreview.value = res.url;
    }
    void refreshNuxtData();
    notify.success(
      type === 'avatar'
        ? 'تصویر پروفایل حذف و به حالت پیش‌فرض برگشت'
        : 'تصویر کاور حذف و به حالت پیش‌فرض برگشت'
    );
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'حذف تصویر ناموفق بود'));
  } finally {
    mediaBusy.value = null;
  }
}

onBeforeUnmount(() => {
  closeCropSession();
});

const logoutDialogOpen = ref(false);
const loggingOut = ref(false);

async function confirmLogout() {
  if (loggingOut.value) return;
  loggingOut.value = true;
  try {
    const auth = useAuth();
    await auth.logout();
    logoutDialogOpen.value = false;
    await navigateTo('/login', { replace: true });
  } finally {
    loggingOut.value = false;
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
                :class="{ 'pointer-events-none opacity-60': mediaBusy !== null || cropPreparing !== null }"
              >
                <IconCamera class="h-3.5 w-3.5" />
                {{
                  cropPreparing === 'cover'
                    ? 'در حال آماده‌سازی...'
                    : mediaBusy === 'cover'
                      ? 'در حال آپلود...'
                      : 'تغییر کاور'
                }}
                <input
                  type="file"
                  :accept="IMAGE_FILE_ACCEPT"
                  class="hidden"
                  :disabled="mediaBusy !== null || cropPreparing !== null"
                  @change="(e) => handleFileSelect('cover', e)"
                />
              </label>

              <button
                v-if="hasCustomCover"
                type="button"
                :disabled="mediaBusy !== null || cropPreparing !== null"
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
                :class="{ 'pointer-events-none opacity-60': mediaBusy !== null || cropPreparing !== null }"
              >
                <IconCamera class="h-3.5 w-3.5" />
                {{
                  cropPreparing === 'avatar'
                    ? 'در حال آماده‌سازی...'
                    : mediaBusy === 'avatar'
                      ? 'در حال آپلود...'
                      : 'تغییر آواتار'
                }}
                <input
                  type="file"
                  :accept="IMAGE_FILE_ACCEPT"
                  class="hidden"
                  :disabled="mediaBusy !== null || cropPreparing !== null"
                  @change="(e) => handleFileSelect('avatar', e)"
                />
              </label>

              <button
                v-if="hasCustomAvatar"
                type="button"
                :disabled="mediaBusy !== null || cropPreparing !== null"
                class="inline-flex items-center gap-1 rounded-full border border-red-500/40 bg-red-500/10 px-3.5 py-2 text-xs font-medium text-red-500 transition hover:bg-red-500/15 active:scale-95 disabled:opacity-60"
                @click="handleResetMedia('avatar')"
              >
                <IconTrash class="h-3.5 w-3.5" />
                حذف آواتار
              </button>
            </div>
          </div>

          <p
            v-if="mediaError"
            class="rounded-xl border border-red-500/30 bg-red-500/10 px-3.5 py-2 text-xs leading-5 text-red-500"
          >
            {{ mediaError }}
          </p>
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

        <div class="border-t border-box-300/70 pt-4">
          <button
            type="button"
            class="flex w-full cursor-pointer items-center justify-center gap-2 rounded-full border border-red-500/30 bg-red-500/10 py-3 text-sm font-semibold text-red-500 transition hover:bg-red-500/15 active:scale-95"
            @click="logoutDialogOpen = true"
          >
            <IconLogout class="h-4.5 w-4.5" />
            <span>خروج از حساب کاربری</span>
          </button>
        </div>
      </div>

      <ConfirmDialog
        :open="logoutDialogOpen"
        title="خروج از حساب کاربری"
        message="آیا از خروج از حساب کاربری مطمئن هستید؟"
        confirm-text="خروج از حساب"
        cancel-text="انصراف"
        :busy="loggingOut"
        @confirm="confirmLogout"
        @cancel="logoutDialogOpen = false"
      />
    </div>

    <ImageCropModal
      :open="Boolean(cropSession)"
      :mode="cropSession?.mode ?? 'avatar'"
      :src="cropSession?.src ?? ''"
      :file-name="cropSession?.fileName"
      :is-gif="cropSession?.isGif"
      :was-converted-from-heic="cropSession?.wasConvertedFromHeic"
      @cancel="closeCropSession"
      @confirm="handleCropConfirm"
      @skip="handleCropSkip"
    />
  </div>
</template>
