<script lang="ts" setup>
import { toJalaali } from 'jalaali-js';
import IconTrash from '~icons/mdi/delete-outline';
import IconReply from '~icons/mdi/reply-outline';
import IconSend from '~icons/mdi/send';
import IconClose from '~icons/mdi/close';
import IconShield from '~icons/mdi/shield-account-outline';
import IconImage from '~icons/mdi/image-outline';
import type { FeedbackItem } from '~~/shared/types';
import { JALALI_MONTHS, toFa } from '~/utils/jalali';

const props = withDefaults(
  defineProps<{
    items: FeedbackItem[];
    isAdmin?: boolean;
    loading?: boolean;
    replyBusyId?: string | null;
    deleteBusyId?: string | null;
    emptyText?: string;
  }>(),
  {
    isAdmin: false,
    loading: false,
    replyBusyId: null,
    deleteBusyId: null,
    emptyText: 'هنوز بازخوردی ثبت نشده است.',
  }
);

const emit = defineEmits<{
  reply: [feedbackId: string, message: string];
  delete: [item: FeedbackItem];
}>();

const openReplyId = ref<string | null>(null);
const replyDrafts = ref<Record<string, string>>({});
const lightboxUrl = ref<string | null>(null);

function formatFeedbackDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  // Use permanent UTC+03:30 offset so SSR and client render identically.
  const tehran = new Date(date.getTime() + 210 * 60_000);
  const { jy, jm, jd } = toJalaali(
    tehran.getUTCFullYear(),
    tehran.getUTCMonth() + 1,
    tehran.getUTCDate()
  );
  const hh = String(tehran.getUTCHours()).padStart(2, '0');
  const mm = String(tehran.getUTCMinutes()).padStart(2, '0');
  return toFa(`${jd} ${JALALI_MONTHS[jm - 1]} ${jy} • ${hh}:${mm}`);
}

function toggleReplyBox(feedbackId: string) {
  openReplyId.value = openReplyId.value === feedbackId ? null : feedbackId;
}

function submitReply(feedbackId: string) {
  const text = (replyDrafts.value[feedbackId] ?? '').trim();
  if (!text) return;
  emit('reply', feedbackId, text);
}

watch(
  () => props.replyBusyId,
  (nextBusy, prevBusy) => {
    if (prevBusy && !nextBusy && openReplyId.value === prevBusy) {
      const targetItem = props.items.find((i) => i.id === prevBusy);
      if (targetItem && targetItem.replies.length > 0) {
        replyDrafts.value[prevBusy] = '';
        openReplyId.value = null;
      }
    }
  }
);
</script>

<template>
  <div>
    <div v-if="loading && items.length === 0" class="flex justify-center py-12">
      <div class="h-8 w-8 animate-spin rounded-full border-3 border-box-300 border-t-accent-500" />
    </div>

    <div
      v-else-if="items.length === 0"
      class="rounded-3xl border border-box-300 bg-box-primary p-8 text-center text-sm text-primary-400 shadow-sm"
    >
      {{ emptyText }}
    </div>

    <div v-else class="flex flex-col gap-3.5">
      <article
        v-for="item in items"
        :key="item.id"
        class="rounded-3xl border border-box-300 bg-box-primary p-4 sm:p-5 shadow-sm transition-colors"
      >
        <!-- Header -->
        <div class="flex items-start justify-between gap-3">
          <div v-if="isAdmin" class="flex min-w-0 items-center gap-2.5">
            <img
              :src="item.author.avatar"
              :alt="item.author.name"
              class="h-10 w-10 flex-shrink-0 rounded-full border border-box-300 object-cover"
            />
            <div class="min-w-0">
              <div class="flex flex-wrap items-center gap-1.5">
                <span class="truncate text-sm font-bold text-primary-700">{{ item.author.name }}</span>
                <span
                  v-if="item.isMine"
                  class="rounded-full border border-box-300 bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-500"
                >
                  شما
                </span>
              </div>
              <div class="mt-0.5 flex flex-wrap items-center gap-2 text-[11px] text-primary-400">
                <span dir="ltr" class="font-mono">@{{ item.author.username }}</span>
                <span>·</span>
                <span>{{ formatFeedbackDate(item.createdAt) }}</span>
              </div>
            </div>
          </div>

          <div v-else class="flex flex-wrap items-center gap-2">
            <span class="text-xs font-semibold text-primary-500">
              {{ formatFeedbackDate(item.createdAt) }}
            </span>
          </div>

          <div class="flex flex-shrink-0 items-center gap-1.5">
            <span
              class="rounded-full px-2.5 py-1 text-[11px] font-semibold"
              :class="
                item.replies.length > 0
                  ? 'border border-emerald-500/30 bg-emerald-500/10 text-emerald-600 dark:text-emerald-400'
                  : 'border border-box-300 bg-box-secondary text-primary-400'
              "
            >
              {{ item.replies.length > 0 ? 'پاسخ داده شده' : 'در انتظار بررسی' }}
            </span>

            <button
              v-if="isAdmin"
              type="button"
              :disabled="deleteBusyId === item.id"
              class="flex h-8 w-8 cursor-pointer items-center justify-center rounded-full border border-red-500/25 bg-red-500/10 text-red-500 transition hover:bg-red-500/20 active:scale-90 disabled:opacity-40"
              title="حذف بازخورد"
              aria-label="حذف بازخورد"
              @click="emit('delete', item)"
            >
              <IconTrash class="h-4 w-4" />
            </button>
          </div>
        </div>

        <!-- Feedback Body -->
        <p
          v-if="item.message"
          class="mt-3 whitespace-pre-line text-sm leading-7 text-primary-700"
        >
          {{ item.message }}
        </p>

        <!-- Attached Images -->
        <div
          v-if="item.imageUrls.length"
          class="mt-3 flex flex-wrap gap-2.5"
        >
          <button
            v-for="(url, idx) in item.imageUrls"
            :key="url"
            type="button"
            class="group relative h-24 w-24 sm:h-28 sm:w-28 cursor-pointer overflow-hidden rounded-2xl border border-box-300 bg-box-secondary shadow-sm transition hover:opacity-95 active:scale-95"
            :aria-label="`مشاهده تصویر پیوست ${toFa(idx + 1)}`"
            @click="lightboxUrl = url"
          >
            <img
              :src="url"
              :alt="`تصویر پیوست ${toFa(idx + 1)}`"
              class="h-full w-full object-cover"
            />
            <span
              class="absolute bottom-1 left-1 flex h-5 w-5 items-center justify-center rounded-full bg-black/55 text-white opacity-85"
            >
              <IconImage class="h-3 w-3" />
            </span>
          </button>
        </div>

        <!-- Replies -->
        <div v-if="item.replies.length" class="mt-4 flex flex-col gap-2.5">
          <div
            v-for="reply in item.replies"
            :key="reply.id"
            class="rounded-2xl border border-accent-500/25 bg-accent-500/5 p-3.5"
          >
            <div class="flex items-center justify-between gap-2">
              <div class="flex items-center gap-2">
                <img
                  v-if="reply.admin?.avatar"
                  :src="reply.admin.avatar"
                  :alt="reply.admin.name"
                  class="h-6 w-6 rounded-full border border-box-300 object-cover"
                />
                <span class="inline-flex items-center gap-1 text-xs font-bold text-accent-500">
                  <IconShield class="h-3.5 w-3.5" />
                  <span>{{ reply.admin?.name ? `پاسخ ${reply.admin.name}` : 'پاسخ مدیریت' }}</span>
                </span>
              </div>
              <span class="text-[11px] text-primary-400">
                {{ formatFeedbackDate(reply.createdAt) }}
              </span>
            </div>
            <p class="mt-2 whitespace-pre-line text-xs sm:text-sm leading-6 text-primary-700">
              {{ reply.message }}
            </p>
          </div>
        </div>

        <!-- Admin Reply Actions -->
        <div v-if="isAdmin" class="mt-3.5 border-t border-box-300/60 pt-3">
          <div v-if="openReplyId !== item.id" class="flex justify-end">
            <button
              type="button"
              class="inline-flex cursor-pointer items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary px-3.5 py-1.5 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="toggleReplyBox(item.id)"
            >
              <IconReply class="h-3.5 w-3.5" />
              <span>{{ item.replies.length ? 'افزودن پاسخ جدید' : 'پاسخ دادن' }}</span>
            </button>
          </div>

          <form v-else class="flex flex-col gap-2.5" @submit.prevent="submitReply(item.id)">
            <textarea
              v-model="replyDrafts[item.id]"
              rows="2"
              maxlength="2000"
              placeholder="پاسخ خود را برای این کاربر بنویسید..."
              class="w-full resize-y rounded-2xl border border-box-300 bg-box-secondary p-3 text-xs sm:text-sm text-primary-700 placeholder-primary-350 outline-none transition focus:border-accent-500"
            />
            <div class="flex items-center justify-end gap-2">
              <button
                type="button"
                class="cursor-pointer rounded-full border border-box-300 bg-box-secondary px-3.5 py-1.5 text-xs font-medium text-primary-500 transition hover:bg-box-tertiary"
                @click="openReplyId = null"
              >
                انصراف
              </button>
              <button
                type="submit"
                :disabled="replyBusyId === item.id || !(replyDrafts[item.id] ?? '').trim()"
                class="inline-flex cursor-pointer items-center gap-1.5 rounded-full bg-accent-500 px-4 py-1.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
              >
                <IconSend class="h-3.5 w-3.5" />
                <span>{{ replyBusyId === item.id ? 'در حال ارسال...' : 'ارسال پاسخ' }}</span>
              </button>
            </div>
          </form>
        </div>
      </article>
    </div>

    <!-- Image Lightbox -->
    <Teleport to="body">
      <Transition
        enter-active-class="transition-opacity duration-150"
        leave-active-class="transition-opacity duration-150"
        enter-from-class="opacity-0"
        leave-to-class="opacity-0"
      >
        <div
          v-if="lightboxUrl"
          class="fixed inset-0 z-[130] flex items-center justify-center bg-black/80 p-4 backdrop-blur-sm"
          @click.self="lightboxUrl = null"
        >
          <button
            type="button"
            class="fixed top-4 left-4 flex h-10 w-10 cursor-pointer items-center justify-center rounded-full bg-black/60 text-white transition hover:bg-black/80"
            aria-label="بستن تصویر"
            @click="lightboxUrl = null"
          >
            <IconClose class="h-5 w-5" />
          </button>
          <img
            :src="lightboxUrl"
            alt="پیش‌نمایش تصویر پیوست"
            class="max-h-[85vh] max-w-full rounded-2xl object-contain shadow-2xl"
          />
        </div>
      </Transition>
    </Teleport>
  </div>
</template>
