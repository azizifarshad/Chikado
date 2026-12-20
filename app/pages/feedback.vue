<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import IconPaperclip from '~icons/mdi/paperclip';
import IconClose from '~icons/mdi/close';
import IconSend from '~icons/mdi/send';
import IconLock from '~icons/mdi/lock-outline';
import IconRefresh from '~icons/mdi/refresh';
import IconShield from '~icons/mdi/shield-account-outline';
import FeedbackList from '~/components/feedback/FeedbackList.vue';
import type { FeedbackItem } from '~~/shared/types';
import { extractApiErrorMessage, IMAGE_FILE_ACCEPT } from '~/utils/imageEditor';
import { toFa } from '~/utils/jalali';

const MAX_IMAGES = 4;
const MAX_MESSAGE_LENGTH = 2000;

const goBack = useGoBack('/');
const auth = useAuth();
const adminUrl = useRuntimeConfig().public.adminUrl;
const notify = useNotify();
const {
  getFeedbacks,
  uploadFeedbackImage,
  createFeedback,
  replyToFeedback,
  deleteFeedback,
} = useFeedback();

const { data: initialItems, status: fetchStatus, refresh } = await useApiFetch<FeedbackItem[]>(
  '/api/v1/feedback'
);

const items = ref<FeedbackItem[]>((initialItems.value as FeedbackItem[] | null) ?? []);
watch(initialItems, (val) => {
  if (Array.isArray(val)) {
    items.value = val as FeedbackItem[];
  }
});

const message = ref('');
const attachedImages = ref<string[]>([]);
const uploadingImages = ref(false);
const submitting = ref(false);
const refreshing = ref(false);
const replyBusyId = ref<string | null>(null);
const deleteBusyId = ref<string | null>(null);
const deletingItem = ref<FeedbackItem | null>(null);
const fileInputRef = ref<HTMLInputElement | null>(null);
const openingAdmin = ref(false);

async function handleOpenAdminFeedback() {
  if (openingAdmin.value) return;
  openingAdmin.value = true;
  try {
    await auth.refreshSession().catch(() => null);
  } finally {
    openingAdmin.value = false;
    window.location.assign(`${adminUrl}/?tab=feedback`);
  }
}

const canSubmit = computed(
  () =>
    !submitting.value &&
    !uploadingImages.value &&
    (message.value.trim().length > 0 || attachedImages.value.length > 0)
);

async function refreshList() {
  if (refreshing.value) return;
  refreshing.value = true;
  try {
    items.value = await getFeedbacks();
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'خطا در دریافت بازخوردها'));
  } finally {
    refreshing.value = false;
  }
}

onMounted(() => {
  void refreshList();
});

function triggerFilePicker() {
  if (uploadingImages.value || attachedImages.value.length >= MAX_IMAGES) return;
  fileInputRef.value?.click();
}

async function handleFileSelect(e: Event) {
  const input = e.target as HTMLInputElement;
  const files = Array.from(input.files ?? []);
  input.value = '';
  if (!files.length) return;

  const remaining = MAX_IMAGES - attachedImages.value.length;
  if (remaining <= 0) {
    notify.warning(`حداکثر ${toFa(MAX_IMAGES)} تصویر می‌توانید پیوست کنید.`);
    return;
  }

  const filesToUpload = files.slice(0, remaining);
  if (files.length > remaining) {
    notify.info(`فقط ${toFa(remaining)} تصویر دیگر قابل پیوست است.`);
  }

  uploadingImages.value = true;
  try {
    for (const file of filesToUpload) {
      const url = await uploadFeedbackImage(file);
      if (!attachedImages.value.includes(url)) {
        attachedImages.value.push(url);
      }
    }
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'آپلود تصویر انجام نشد'));
  } finally {
    uploadingImages.value = false;
  }
}

function removeAttachedImage(index: number) {
  attachedImages.value.splice(index, 1);
}

async function handleSubmit() {
  if (!canSubmit.value) return;
  submitting.value = true;
  try {
    const created = await createFeedback({
      message: message.value.trim(),
      imageUrls: attachedImages.value,
    });
    items.value = [created, ...items.value];
    message.value = '';
    attachedImages.value = [];
    notify.success('نظر شما با موفقیت ثبت شد');
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'ثبت بازخورد ناموفق بود'));
  } finally {
    submitting.value = false;
  }
}

async function handleReply(feedbackId: string, replyText: string) {
  if (replyBusyId.value) return;
  replyBusyId.value = feedbackId;
  try {
    const updated = await replyToFeedback(feedbackId, { message: replyText });
    items.value = items.value.map((item) => (item.id === feedbackId ? updated : item));
    notify.success('پاسخ شما ثبت شد');
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'ثبت پاسخ ناموفق بود'));
  } finally {
    replyBusyId.value = null;
  }
}

function requestDelete(item: FeedbackItem) {
  deletingItem.value = item;
}

async function confirmDelete() {
  const target = deletingItem.value;
  if (!target || deleteBusyId.value) return;
  deleteBusyId.value = target.id;
  try {
    await deleteFeedback(target.id);
    items.value = items.value.filter((item) => item.id !== target.id);
    deletingItem.value = null;
    notify.info('بازخورد حذف شد');
  } catch (err: unknown) {
    notify.error(extractApiErrorMessage(err, 'حذف بازخورد ناموفق بود'));
  } finally {
    deleteBusyId.value = null;
  }
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-28 pt-6">
    <div class="mx-auto w-full max-w-2xl px-4 sm:px-6">
      <header class="flex items-center justify-between pb-4">
        <button
          type="button"
          class="flex h-10 w-10 cursor-pointer items-center justify-center rounded-full bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90"
          aria-label="بازگشت"
          @click="goBack"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>

        <h1 class="text-lg font-bold text-primary-700 sm:text-xl">بازخورد و نظرات</h1>

        <button
          type="button"
          :disabled="refreshing"
          class="flex h-10 w-10 cursor-pointer items-center justify-center rounded-full bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-50"
          aria-label="به‌روزرسانی"
          @click="refreshList"
        >
          <IconRefresh class="h-5 w-5" :class="refreshing ? 'animate-spin' : ''" />
        </button>
      </header>

      <!-- Admin Notice -->
      <div
        v-if="auth.isAdmin.value"
        class="mb-4 flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-accent-500/30 bg-accent-500/10 px-4 py-3 text-xs font-medium text-accent-500"
      >
        <div class="flex items-center gap-2">
          <IconShield class="h-4.5 w-4.5 flex-shrink-0" />
          <span>مدیریت کاربران و پاسخ‌دهی به بازخوردها در دو تب مجزا در پنل مدیریت قرار دارد.</span>
        </div>
        <a
          :href="`${adminUrl}/?tab=feedback`"
          class="rounded-full bg-accent-500 px-3.5 py-1.5 text-[11px] font-semibold text-white shadow-sm transition hover:bg-accent-600"
          :class="{ 'pointer-events-none opacity-60': openingAdmin }"
          @click.prevent="handleOpenAdminFeedback"
        >
          {{ openingAdmin ? 'در حال انتقال...' : 'باز کردن پنل مدیریت' }}
        </a>
      </div>

      <!-- New Feedback Form -->
      <section v-if="!auth.isAdmin.value" class="rounded-3xl border border-box-300 bg-box-primary p-5 shadow-sm sm:p-6">
        <div class="flex items-start justify-between gap-2">
          <div>
            <h2 class="text-sm font-bold text-primary-700 sm:text-base">
              ارسال نظر، پیشنهاد یا گزارش مشکل
            </h2>
            <p class="mt-1 flex items-center gap-1.5 text-xs text-primary-400">
              <IconLock class="h-3.5 w-3.5 flex-shrink-0 text-accent-500" />
              <span>نظرات شما کاملاً خصوصی است و فقط برای شما و مدیر سایت نمایش داده می‌شود.</span>
            </p>
          </div>
        </div>

        <form class="mt-4 flex flex-col gap-3.5" @submit.prevent="handleSubmit">
          <div class="flex flex-col gap-1.5">
            <textarea
              v-model="message"
              rows="4"
              :maxlength="MAX_MESSAGE_LENGTH"
              placeholder="نظر، ایده یا مشکلی که دیده‌اید را اینجا بنویسید..."
              class="w-full resize-y rounded-2xl border border-box-300 bg-box-secondary p-3.5 text-sm leading-6 text-primary-700 placeholder-primary-350 outline-none transition focus:border-accent-500"
            />
            <div class="flex items-center justify-between px-1 text-[11px] text-primary-400">
              <span>در صورت نیاز می‌توانید تا {{ toFa(MAX_IMAGES) }} تصویر پیوست کنید.</span>
              <span>{{ toFa(message.length) }} / {{ toFa(MAX_MESSAGE_LENGTH) }}</span>
            </div>
          </div>

          <!-- Attached Images Previews -->
          <div v-if="attachedImages.length" class="flex flex-wrap gap-2.5">
            <div
              v-for="(url, index) in attachedImages"
              :key="url"
              class="relative h-20 w-20 overflow-hidden rounded-2xl border border-box-300 bg-box-secondary shadow-sm"
            >
              <img :src="url" alt="تصویر پیوست" class="h-full w-full object-cover" />
              <button
                type="button"
                class="absolute top-1 left-1 flex h-6 w-6 cursor-pointer items-center justify-center rounded-full bg-black/65 text-white transition hover:bg-black/85"
                aria-label="حذف تصویر"
                @click="removeAttachedImage(index)"
              >
                <IconClose class="h-3.5 w-3.5" />
              </button>
            </div>
          </div>

          <input
            ref="fileInputRef"
            type="file"
            multiple
            :accept="IMAGE_FILE_ACCEPT"
            class="hidden"
            @change="handleFileSelect"
          />

          <div class="flex flex-wrap items-center justify-between gap-3 pt-1">
            <button
              type="button"
              :disabled="uploadingImages || attachedImages.length >= MAX_IMAGES"
              class="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary px-4 py-2 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:cursor-not-allowed disabled:opacity-50"
              @click="triggerFilePicker"
            >
              <IconPaperclip class="h-4 w-4 -rotate-45 text-accent-500" />
              <span>
                {{
                  uploadingImages
                    ? 'در حال پیوست تصویر...'
                    : `پیوست تصویر (${toFa(attachedImages.length)}/${toFa(MAX_IMAGES)})`
                }}
              </span>
            </button>

            <button
              type="submit"
              :disabled="!canSubmit"
              class="inline-flex cursor-pointer items-center gap-2 rounded-full bg-accent-500 px-6 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-50"
            >
              <IconSend class="h-4 w-4" />
              <span>{{ submitting ? 'در حال ثبت...' : 'ثبت نظر' }}</span>
            </button>
          </div>
        </form>
      </section>

      <!-- Feedback History List -->
      <section class="mt-6">
        <div class="mb-3 flex items-center justify-between px-1">
          <h2 class="text-sm font-bold text-primary-700 sm:text-base">
            {{ auth.isAdmin.value ? 'همه بازخوردهای کاربران' : 'نظرات ارسالی شما' }}
          </h2>
          <span class="rounded-full border border-box-300 bg-box-primary px-2.5 py-0.5 text-xs font-semibold text-primary-500">
            {{ toFa(items.length) }} مورد
          </span>
        </div>

        <FeedbackList
          :items="items"
          :is-admin="auth.isAdmin.value"
          :loading="fetchStatus === 'pending'"
          :reply-busy-id="replyBusyId"
          :delete-busy-id="deleteBusyId"
          :empty-text="auth.isAdmin.value ? 'هنوز بازخوردی از کاربران ثبت نشده است.' : 'شما هنوز نظری ثبت نکرده‌اید.'"
          @reply="handleReply"
          @delete="requestDelete"
        />
      </section>
    </div>

    <ConfirmDialog
      :open="deletingItem !== null"
      title="حذف بازخورد"
      :message="
        deletingItem
          ? `آیا از حذف بازخورد «${deletingItem.author.name}» مطمئن هستید؟ این عمل قابل بازگشت نیست.`
          : ''
      "
      confirm-text="حذف بازخورد"
      :busy="deleteBusyId !== null"
      @confirm="confirmDelete"
      @cancel="deletingItem = null"
    />
  </div>
</template>
