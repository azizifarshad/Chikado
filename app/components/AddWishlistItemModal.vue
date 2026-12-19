<script lang="ts" setup>
import { ref, computed, nextTick, onBeforeUnmount, watch } from 'vue';
import type {
  ProfileResponse,
  WishlistEntry,
  WishlistLinkPreview,
  WishlistVisibility,
} from '~~/shared/types';
import {
  formatPrice,
  formatPriceInPersianWords,
  formatThousandGroupedDigits,
  formatThousandTomanInput,
  parsePriceFromThousandTomanInput,
} from '~/utils/format';
import { toEnglishDigits } from '~/utils/username';
import {
  extractApiErrorMessage,
  IMAGE_FILE_ACCEPT,
  isGifCandidate,
  prepareImageFileForEditor,
  revokeObjectUrlSafely,
  validateRawImageForDirectUpload,
} from '~/utils/imageEditor';

import IconImagePlus from '~icons/mdi/image-plus-outline';
import IconLink from '~icons/mdi/link-variant';
import IconClose from '~icons/mdi/close';
import IconCrop from '~icons/mdi/crop';

const props = defineProps<{
  editItem?: {
    item: WishlistEntry;
    visibility?: WishlistVisibility;
  } | null;
}>();

const emit = defineEmits<{
  close: [];
  saved: [item: WishlistEntry];
}>();

const { addItem, updateItem, uploadImage, previewLink, lastUploadError, lastActionError } = useWishlist();
const { currentUserId } = useUsers();
const notify = useNotify();

const DEFAULT_WISHLIST_IMAGE = '/images/wishlist-placeholder.webp';
const LEGACY_WISHLIST_IMAGES = new Set([
  '/images/wishlist-1.jpg',
  '/images/wishlist-2.jpg',
  '/images/wishlist-3.jpg',
  '/images/wishlist-4.jpg',
]);

function isDefaultWishlistImage(url?: string | null): boolean {
  if (!url) return true;
  const normalized = url.trim().toLowerCase();
  return normalized === DEFAULT_WISHLIST_IMAGE || LEGACY_WISHLIST_IMAGES.has(normalized);
}

const isEditMode = computed(() => Boolean(props.editItem));

const title = ref('');
const link = ref('');
const note = ref('');
const price = ref<string>('');
const visibility = ref<WishlistVisibility>('followers');
const followersTitle = ref('لیست کادو من');
const closeFriendsTitle = ref('لیست کادو دوستای خاص');

const imageFile = ref<File | null>(null);
const imagePreview = ref('');
const fileInput = ref<HTMLInputElement | null>(null);
const isLocalPreview = ref(false);
const isPreparingImage = ref(false);

type CropSession = {
  src: string;
  fileName: string;
  isGif: boolean;
  wasConvertedFromHeic: boolean;
  originalFile: File | null;
  ownsBlobUrl: boolean;
};

const cropSession = ref<CropSession | null>(null);

const errorMessage = ref('');
const isSubmitting = ref(false);

const isCrawlingLink = ref(false);
const linkCrawlHint = ref('');
const linkCrawlHintSuccess = ref(false);
const pendingCrawlData = ref<WishlistLinkPreview | null>(null);

let crawlTimer: ReturnType<typeof setTimeout> | undefined;
let crawlSeq = 0;
let lastCrawledUrl = '';
let suppressLinkWatch = false;

function extractCandidateHttpUrl(raw: string): string | null {
  const trimmed = raw.trim();
  if (!trimmed) return null;

  const embedded = trimmed.match(/https?:\/\/[^\s<>"']+/i)?.[0];
  if (embedded) {
    const cleaned = embedded.replace(/[.,;)\]}>»"'،؛]+$/, '');
    try {
      const parsed = new URL(cleaned);
      if (parsed.hostname.includes('.')) {
        return parsed.href;
      }
    } catch {
      return null;
    }
    return null;
  }

  if (!/\s/.test(trimmed) && /^([a-z0-9-]+\.)+[a-z]{2,}(:\d+)?(\/.*)?$/i.test(trimmed)) {
    const cleaned = trimmed.replace(/[.,;)\]}>»"'،؛]+$/, '');
    try {
      const parsed = new URL(`https://${cleaned}`);
      if (parsed.hostname.includes('.')) {
        return parsed.href;
      }
    } catch {
      return null;
    }
  }

  return null;
}

function hasUserEnteredGiftDetails(): boolean {
  return (
    title.value.trim().length > 0 ||
    Boolean(imagePreview.value) ||
    parsedPriceTomans.value > 0
  );
}

function applyCrawledData(data: WishlistLinkPreview) {
  if (data.title) {
    title.value = data.title.slice(0, 150);
  }

  if (data.imageUrl) {
    closeCropSession();
    if (isLocalPreview.value) {
      revokeObjectUrlSafely(imagePreview.value);
    }
    imageFile.value = null;
    isLocalPreview.value = false;
    imagePreview.value = data.imageUrl;
  }

  if (data.priceTomans && data.priceTomans > 0) {
    const formatted = formatThousandTomanInput(data.priceTomans);
    if (formatted) {
      price.value = formatted;
    }
  }
}

async function runLinkCrawl(candidateUrl: string) {
  const seq = ++crawlSeq;
  lastCrawledUrl = candidateUrl;
  isCrawlingLink.value = true;
  linkCrawlHint.value = '';
  linkCrawlHintSuccess.value = false;

  try {
    const res = await previewLink(candidateUrl);
    if (seq !== crawlSeq) return;

    if (!res) {
      linkCrawlHint.value = 'امکان دریافت خودکار اطلاعات از این لینک نبود؛ می‌توانید دستی وارد کنید.';
      return;
    }

    if (res.normalizedUrl && res.normalizedUrl !== link.value.trim()) {
      suppressLinkWatch = true;
      link.value = res.normalizedUrl;
      lastCrawledUrl = res.normalizedUrl;
      await nextTick();
      suppressLinkWatch = false;
    }

    const hasUsefulData =
      res.foundAny &&
      (Boolean(res.title) || Boolean(res.imageUrl) || Boolean(res.priceTomans && res.priceTomans > 0));

    if (!hasUsefulData) {
      linkCrawlHint.value =
        res.message || 'اطلاعاتی از این لینک قابل دریافت نبود؛ می‌توانید مشخصات را دستی وارد کنید.';
      return;
    }

    if (hasUserEnteredGiftDetails()) {
      pendingCrawlData.value = res;
      return;
    }

    applyCrawledData(res);
    linkCrawlHintSuccess.value = true;
    linkCrawlHint.value =
      res.sourceType === 'instagram'
        ? 'اطلاعات صفحه/محصول اینستاگرام از لینک دریافت شد.'
        : 'اطلاعات کادو از لینک دریافت شد.';
    notify.success('اطلاعات از لینک دریافت شد');
  } finally {
    if (seq === crawlSeq) {
      isCrawlingLink.value = false;
    }
  }
}

function scheduleLinkCrawl(immediate = false) {
  if (crawlTimer) {
    clearTimeout(crawlTimer);
  }
  const candidate = extractCandidateHttpUrl(link.value);
  if (!candidate) {
    linkCrawlHint.value = '';
    linkCrawlHintSuccess.value = false;
    if (!link.value.trim()) {
      lastCrawledUrl = '';
    }
    return;
  }
  if (candidate === lastCrawledUrl) {
    return;
  }
  crawlTimer = setTimeout(() => {
    void runLinkCrawl(candidate);
  }, immediate ? 40 : 450);
}

function handleLinkPaste() {
  void nextTick(() => {
    scheduleLinkCrawl(true);
  });
}

function confirmReplaceWithCrawledData() {
  const data = pendingCrawlData.value;
  pendingCrawlData.value = null;
  if (!data) return;

  applyCrawledData(data);
  linkCrawlHintSuccess.value = true;
  linkCrawlHint.value = 'اطلاعات فرم از لینک جایگزین شد.';
  notify.success('اطلاعات از لینک جایگزین شد');
}

function keepManualData() {
  pendingCrawlData.value = null;
  linkCrawlHintSuccess.value = false;
  linkCrawlHint.value = 'اطلاعاتی که خودتان وارد کرده‌اید حفظ شد.';
}

watch(link, () => {
  if (suppressLinkWatch) return;
  scheduleLinkCrawl(false);
});

function closeCropSession() {
  if (cropSession.value?.ownsBlobUrl) {
    revokeObjectUrlSafely(cropSession.value.src);
  }
  cropSession.value = null;
}

watch(
  () => props.editItem,
  (val) => {
    if (crawlTimer) clearTimeout(crawlTimer);
    crawlSeq++;
    isCrawlingLink.value = false;
    pendingCrawlData.value = null;
    linkCrawlHint.value = '';
    linkCrawlHintSuccess.value = false;
    suppressLinkWatch = true;

    closeCropSession();
    if (isLocalPreview.value) {
      revokeObjectUrlSafely(imagePreview.value);
    }
    imageFile.value = null;
    isLocalPreview.value = false;

    if (val) {
      title.value = val.item.title;
      link.value = val.item.shopUrl ?? '';
      lastCrawledUrl = extractCandidateHttpUrl(link.value) ?? '';
      note.value = val.item.brand ?? '';
      price.value = formatThousandTomanInput(val.item.price);
      visibility.value = val.visibility ?? 'followers';
      imagePreview.value = isDefaultWishlistImage(val.item.image) ? '' : val.item.image;
    } else {
      title.value = '';
      link.value = '';
      lastCrawledUrl = '';
      note.value = '';
      price.value = '';
      visibility.value = 'followers';
      imagePreview.value = '';
    }
    errorMessage.value = '';
    void nextTick(() => {
      suppressLinkWatch = false;
    });
  },
  { immediate: true }
);

void apiFetch<ProfileResponse>('/api/v1/profile')
  .then((profile) => {
    const f = profile.user.wishlists?.find((w) => w.visibility === 'followers');
    const cf = profile.user.wishlists?.find((w) => w.visibility === 'close_friends');
    if (f?.title) followersTitle.value = f.title;
    if (cf?.title) closeFriendsTitle.value = cf.title;
  })
  .catch(() => {});

const isFormValid = computed(() => {
  return title.value.trim().length > 0;
});

const parsedPriceTomans = computed(() => parsePriceFromThousandTomanInput(price.value));
const priceInWords = computed(() => formatPriceInPersianWords(parsedPriceTomans.value));
const priceInputEl = ref<HTMLInputElement | null>(null);

function focusPriceInput() {
  priceInputEl.value?.focus();
}

function handlePriceInput(event: Event) {
  const el = event.target as HTMLInputElement;
  const rawVal = el.value;
  const prevVal = price.value;
  const caretPos = el.selectionStart ?? rawVal.length;

  const prevDigits = toEnglishDigits(prevVal).replace(/\D+/g, '');
  let nextDigits = toEnglishDigits(rawVal).replace(/\D+/g, '').slice(0, 9);

  let digitsBeforeCaret = toEnglishDigits(rawVal.slice(0, caretPos)).replace(/\D+/g, '').length;

  if (rawVal.length < prevVal.length && nextDigits === prevDigits && digitsBeforeCaret > 0) {
    nextDigits = nextDigits.slice(0, digitsBeforeCaret - 1) + nextDigits.slice(digitsBeforeCaret);
    digitsBeforeCaret--;
  }

  const formatted = formatThousandGroupedDigits(nextDigits);
  const leadingZerosRemoved = Math.max(0, nextDigits.length - nextDigits.replace(/^0+/, '').length);
  const targetDigitsBeforeCaret = Math.max(0, digitsBeforeCaret - leadingZerosRemoved);

  price.value = formatted;
  if (el.value !== formatted) {
    el.value = formatted;
  }

  let newCaret = 0;
  let seenDigits = 0;
  while (newCaret < formatted.length && seenDigits < targetDigitsBeforeCaret) {
    if (formatted[newCaret]! >= '0' && formatted[newCaret]! <= '9') {
      seenDigits++;
    }
    newCaret++;
  }
  el.setSelectionRange?.(newCaret, newCaret);
}

function openFilePicker() {
  if (isPreparingImage.value || isSubmitting.value) return;
  fileInput.value?.click();
}

async function handleImageChange(event: Event) {
  const target = event.target as HTMLInputElement;
  const file = target.files?.[0];
  target.value = '';

  if (!file || isPreparingImage.value) return;

  errorMessage.value = '';
  isPreparingImage.value = true;

  try {
    const prepared = await prepareImageFileForEditor(file);
    closeCropSession();
    cropSession.value = {
      src: prepared.src,
      fileName: prepared.fileName,
      isGif: prepared.isGif,
      wasConvertedFromHeic: prepared.wasConvertedFromHeic,
      originalFile: prepared.originalFile,
      ownsBlobUrl: prepared.ownsBlobUrl,
    };
  } catch (err: unknown) {
    const msg = extractApiErrorMessage(err, 'فایل انتخاب‌شده معتبر نیست.');
    errorMessage.value = msg;
    notify.error(msg);
  } finally {
    isPreparingImage.value = false;
  }
}

function openExistingImageCropper() {
  if (!imagePreview.value || isPreparingImage.value || isSubmitting.value) return;

  errorMessage.value = '';
  closeCropSession();

  const existingIsGif = imageFile.value
    ? isGifCandidate(imageFile.value)
    : /\.gif(?:[?#]|$)/i.test(imagePreview.value);

  cropSession.value = {
    src: imagePreview.value,
    fileName: imageFile.value?.name || 'wishlist-image.webp',
    isGif: existingIsGif,
    wasConvertedFromHeic: false,
    originalFile: null,
    ownsBlobUrl: false,
  };
}

function handleCropConfirm(croppedFile: File) {
  const nextPreviewUrl = URL.createObjectURL(croppedFile);
  if (isLocalPreview.value) {
    revokeObjectUrlSafely(imagePreview.value);
  }
  imageFile.value = croppedFile;
  imagePreview.value = nextPreviewUrl;
  isLocalPreview.value = true;
  errorMessage.value = '';
  closeCropSession();
}

function handleCropSkip() {
  const activeSession = cropSession.value;
  if (!activeSession) return;

  if (activeSession.originalFile) {
    const directErr = validateRawImageForDirectUpload(activeSession.originalFile);
    if (directErr) {
      notify.error(directErr);
      return;
    }

    const nextPreviewUrl = URL.createObjectURL(activeSession.originalFile);
    if (isLocalPreview.value) {
      revokeObjectUrlSafely(imagePreview.value);
    }
    imageFile.value = activeSession.originalFile;
    imagePreview.value = nextPreviewUrl;
    isLocalPreview.value = true;
    errorMessage.value = '';
  }

  closeCropSession();
}

function removeImage() {
  closeCropSession();
  if (isLocalPreview.value) {
    revokeObjectUrlSafely(imagePreview.value);
  }

  imageFile.value = null;
  imagePreview.value = '';
  isLocalPreview.value = false;

  if (fileInput.value) {
    fileInput.value.value = '';
  }
}

async function handleAddItem() {
  if (!isFormValid.value || isSubmitting.value) {
    if (!isFormValid.value) errorMessage.value = 'لطفاً عنوان آیتم را وارد کنید.';
    return;
  }

  errorMessage.value = '';
  isSubmitting.value = true;

  try {
    let uploadedImageUrl = imagePreview.value || DEFAULT_WISHLIST_IMAGE;
    if (imageFile.value) {
      const uploaded = await uploadImage(imageFile.value);
      if (!uploaded) {
        errorMessage.value = lastUploadError.value || 'آپلود تصویر با خطا مواجه شد.';
        return;
      }
      uploadedImageUrl = uploaded;
    }

    const tomansPrice = parsedPriceTomans.value;
    const finalLink = extractCandidateHttpUrl(link.value) ?? link.value.trim();

    if (props.editItem) {
      const updated = await updateItem(props.editItem.item.id, {
        title: title.value.trim(),
        link: finalLink,
        note: note.value.trim(),
        price: tomansPrice,
        image: uploadedImageUrl,
        visibility: visibility.value,
      });

      if (!updated) {
        errorMessage.value = lastActionError.value || 'ویرایش کادو با خطا مواجه شد.';
        notify.error(errorMessage.value);
        return;
      }

      void refreshNuxtData();
      notify.success('تغییرات کادو ذخیره شد');
      emit('saved', updated);
      emit('close');
      return;
    }

    const ownerId = currentUserId.value;
    if (!ownerId) {
      errorMessage.value = 'ابتدا وارد حساب کاربری شوید.';
      return;
    }

    const created = await addItem(ownerId, {
      title: title.value.trim(),
      link: finalLink || undefined,
      note: note.value.trim() || undefined,
      price: tomansPrice > 0 ? tomansPrice : undefined,
      image: uploadedImageUrl,
      visibility: visibility.value,
    });

    if (!created) {
      errorMessage.value = lastActionError.value || 'ثبت کادو با خطا مواجه شد.';
      notify.error(errorMessage.value);
      return;
    }

    void refreshNuxtData();
    notify.success('کادو با موفقیت به لیست کادو اضافه شد');
    emit('saved', created);
    emit('close');
  } catch (err: unknown) {
    errorMessage.value = extractApiErrorMessage(
      err,
      'خطایی در ثبت کادو رخ داد. لطفاً اتصال اینترنت را بررسی کرده و دوباره تلاش کنید.'
    );
    notify.error(errorMessage.value);
  } finally {
    isSubmitting.value = false;
  }
}

function goBack() {
  emit('close');
}

function handleBackdropClick(event: MouseEvent) {
  if (event.target === event.currentTarget) {
    emit('close');
  }
}

onBeforeUnmount(() => {
  if (crawlTimer) clearTimeout(crawlTimer);
  crawlSeq++;
  closeCropSession();
  if (isLocalPreview.value) {
    revokeObjectUrlSafely(imagePreview.value);
  }
});
</script>

<template>
  <!-- Backdrop -->
  <div
    class="fixed inset-0 z-[100] flex items-end justify-center bg-black/40 px-0 backdrop-blur-sm sm:items-center sm:px-4"
    @click="handleBackdropClick"
  >
    <!-- Modal -->
    <div
      dir="rtl"
      class="flex max-h-[92vh] w-full flex-col overflow-hidden rounded-t-[28px] bg-background-secondary shadow-2xl sm:max-w-lg sm:rounded-[28px]"
    >
      <!-- Modal Header -->
      <header
        class="flex shrink-0 items-center justify-end border-b border-box-300 px-5 py-4"
      >
        <button
          type="button"
          @click="goBack"
          aria-label="بستن"
          class="flex h-9 w-9 items-center justify-center rounded-full bg-box-secondary text-primary-700 transition active:scale-90"
        >
          <IconClose class="h-5 w-5" />
        </button>
      </header>

      <!-- Scrollable Content -->
      <div class="overflow-y-auto px-5 pb-8 pt-5">
        <!-- Title -->
        <section class="mb-8 text-center">
          <h1 class="text-lg font-bold text-primary-700">
            {{ isEditMode ? 'ویرایش کادو' : 'چیزی که دوستش داری اضافه کن' }}
          </h1>

          <p class="mt-1 text-xs leading-5 text-primary-400">
            {{
              isEditMode
                ? 'مشخصات کادو یا لیست کادو مقصد آن را تغییر بده.'
                : 'علاقه‌مندی‌های خود را با دوستانت به اشتراک بگذار تا بتوانند آن‌ها را برایت بخرند.'
            }}
          </p>
        </section>

        <!-- Form -->
        <form
          class="flex flex-col gap-5"
          @submit.prevent="handleAddItem"
        >
          <!-- Target wishlist selector -->
          <div class="flex flex-col gap-2">
            <span class="text-xs font-medium text-primary-400">
              {{ isEditMode ? 'در کدام لیست باشد؟' : 'افزودن به کدام لیست؟' }}
            </span>
            <div class="grid grid-cols-2 gap-2">
              <button
                type="button"
                class="flex flex-col items-start gap-0.5 rounded-2xl border px-3.5 py-2.5 text-right transition active:scale-[0.98]"
                :class="
                  visibility === 'followers'
                    ? 'border-accent-500 bg-accent-500/10 ring-1 ring-accent-500'
                    : 'border-box-300 bg-box-primary hover:bg-box-secondary'
                "
                @click="visibility = 'followers'"
              >
                <span class="truncate w-full text-xs font-bold text-primary-700">
                  {{ followersTitle }}
                </span>
                <span class="text-[10px] text-primary-400">همه دنبال‌کننده‌ها می‌بینند</span>
              </button>

              <button
                type="button"
                class="flex flex-col items-start gap-0.5 rounded-2xl border px-3.5 py-2.5 text-right transition active:scale-[0.98]"
                :class="
                  visibility === 'close_friends'
                    ? 'border-emerald-500 bg-emerald-500/10 ring-1 ring-emerald-500'
                    : 'border-box-300 bg-box-primary hover:bg-box-secondary'
                "
                @click="visibility = 'close_friends'"
              >
                <span class="truncate w-full text-xs font-bold text-primary-700">
                  {{ closeFriendsTitle }}
                </span>
                <span class="text-[10px] text-emerald-600 dark:text-emerald-400">فقط دوستای خاص</span>
              </button>
            </div>
          </div>

          <!-- Link -->
          <div class="flex flex-col gap-2">
            <label
              for="item-link"
              class="text-xs font-medium text-primary-700"
            >
              لینک
            </label>

            <div
              class="flex h-12 items-center gap-2 rounded-xl border border-box-300 bg-box-primary px-3 focus-within:border-primary-400"
            >
              <IconLink
                class="h-5 w-5 shrink-0 text-primary-400"
              />

              <input
                id="item-link"
                v-model="link"
                type="text"
                inputmode="url"
                dir="ltr"
                placeholder="https://..."
                class="h-full min-w-0 flex-1 bg-transparent text-left text-sm text-primary-500 outline-none placeholder:text-primary-350"
                @paste="handleLinkPaste"
              />

              <svg
                v-if="isCrawlingLink"
                class="h-4 w-4 shrink-0 animate-spin text-accent-500"
                fill="none"
                viewBox="0 0 24 24"
                aria-label="در حال دریافت اطلاعات"
              >
                <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
                <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
              </svg>
            </div>

            <p
              v-if="isCrawlingLink"
              class="text-[11px] text-primary-400"
            >
              در حال دریافت اطلاعات از لینک...
            </p>
            <p
              v-else-if="linkCrawlHint"
              class="text-[11px]"
              :class="linkCrawlHintSuccess ? 'text-emerald-600 dark:text-emerald-400' : 'text-primary-400'"
            >
              {{ linkCrawlHint }}
            </p>
          </div>

          <!-- Image upload -->
          <div>
            <input
              ref="fileInput"
              type="file"
              :accept="IMAGE_FILE_ACCEPT"
              class="hidden"
              @change="handleImageChange"
            />

            <!-- Empty image state -->
            <button
              v-if="!imagePreview"
              type="button"
              :disabled="isPreparingImage || isSubmitting"
              @click="openFilePicker"
              class="flex h-[168px] w-full flex-col items-center justify-center gap-2 rounded-2xl border border-dashed border-primary-400 bg-box-primary text-primary-400 transition active:scale-[0.99] disabled:opacity-60"
            >
              <IconImagePlus class="h-8 w-8" />

              <span class="text-sm font-medium">
                {{ isPreparingImage ? 'در حال آماده‌سازی تصویر...' : 'عکس بارگذاری کنید' }}
              </span>
            </button>

            <!-- Image preview -->
            <div
              v-else
              class="relative h-[168px] overflow-hidden rounded-2xl border border-box-300 bg-box-primary"
            >
              <img
                :src="imagePreview"
                alt="پیش‌نمایش عکس آیتم"
                class="h-full w-full object-contain"
              />

              <button
                type="button"
                @click="removeImage"
                aria-label="حذف عکس"
                class="absolute left-3 top-3 flex h-8 w-8 items-center justify-center rounded-full bg-white/90 text-[#070707] shadow-sm"
              >
                <IconClose class="h-4 w-4" />
              </button>

              <div class="absolute bottom-3 right-3 flex items-center gap-2">
                <button
                  type="button"
                  :disabled="isPreparingImage || isSubmitting"
                  @click="openFilePicker"
                  class="rounded-full bg-white/90 px-3 py-1.5 text-xs font-medium text-[#070707] shadow-sm disabled:opacity-60"
                >
                  {{ isPreparingImage ? 'در حال آماده‌سازی...' : 'تغییر عکس' }}
                </button>

                <button
                  type="button"
                  :disabled="isPreparingImage || isSubmitting"
                  @click="openExistingImageCropper"
                  class="inline-flex items-center gap-1 rounded-full bg-white/90 px-3 py-1.5 text-xs font-medium text-[#070707] shadow-sm disabled:opacity-60"
                >
                  <IconCrop class="h-3.5 w-3.5" />
                  برش تصویر
                </button>
              </div>
            </div>

            <p
              v-if="errorMessage"
              class="mt-2 text-xs text-red-500"
            >
              {{ errorMessage }}
            </p>
          </div>

          <!-- Title -->
          <div class="flex flex-col gap-2">
            <label
              for="item-title"
              class="text-xs font-medium text-primary-700"
            >
              عنوان آیتم
            </label>

            <input
              id="item-title"
              v-model="title"
              type="text"
              required
              maxlength="150"
              placeholder="مثال: ماگ سرامیکی"
              class="h-12 w-full rounded-xl border border-box-300 bg-box-primary px-4 text-sm text-primary-500 outline-none placeholder:text-primary-350 focus:border-primary-400"
            />
          </div>

          <!-- Note -->
          <div class="flex flex-col gap-2">
            <label
              for="item-note"
              class="text-xs font-medium text-primary-700"
            >
              یادداشت
            </label>

            <textarea
              id="item-note"
              v-model="note"
              rows="2"
              maxlength="500"
              placeholder="جزئیات موردنظرت را اضافه کن (سایز، رنگ، ...)"
              class="min-h-[52px] w-full resize-y rounded-xl border border-box-300 bg-box-primary px-4 py-3 text-sm text-primary-500 outline-none placeholder:text-primary-350 focus:border-primary-400"
            />
          </div>

          <!-- Price -->
          <div class="flex flex-col gap-2">
            <label
              for="item-price"
              class="text-xs font-medium text-primary-700"
            >
              قیمت تقریبی
            </label>

            <div
              dir="ltr"
              class="flex h-12 w-full cursor-text items-center rounded-xl border border-box-300 bg-box-primary px-4 focus-within:border-primary-400"
              @click="focusPriceInput"
            >
              <span class="mr-2 shrink-0 select-none text-xs text-primary-400">
                تومان
              </span>
              <input
                id="item-price"
                ref="priceInputEl"
                :value="price"
                type="text"
                inputmode="numeric"
                dir="ltr"
                autocomplete="off"
                placeholder="0"
                class="w-full min-w-0 bg-transparent p-0 text-right text-sm tabular-nums text-primary-500 outline-none placeholder:text-primary-350"
                @input="handlePriceInput"
              />
              <span
                class="shrink-0 select-none text-sm tabular-nums"
                :class="price ? 'text-primary-500' : 'text-primary-350'"
              >.000</span>
            </div>

            <p
              v-if="priceInWords"
              class="text-xs font-medium text-accent-500"
            >
              {{ priceInWords }}
            </p>
          </div>

          <!-- Submit -->
          <button
            type="submit"
            :disabled="!isFormValid || isSubmitting"
            class="mt-1 flex h-[52px] w-full items-center justify-center rounded-2xl bg-accent-500 text-sm font-semibold text-white transition active:scale-[0.98] disabled:cursor-not-allowed disabled:opacity-50"
          >
            <span v-if="!isSubmitting">{{ isEditMode ? 'ذخیره تغییرات' : 'افزودن به لیست کادو' }}</span>
            <span v-else class="flex items-center gap-2">
              <svg class="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
                <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
              </svg>
              {{ isEditMode ? 'در حال ذخیره...' : 'در حال افزودن...' }}
            </span>
          </button>
        </form>
      </div>
    </div>

    <ImageCropModal
      :open="Boolean(cropSession)"
      mode="wishlist"
      :src="cropSession?.src ?? ''"
      :file-name="cropSession?.fileName"
      :is-gif="cropSession?.isGif"
      :was-converted-from-heic="cropSession?.wasConvertedFromHeic"
      @cancel="closeCropSession"
      @confirm="handleCropConfirm"
      @skip="handleCropSkip"
    />

    <Teleport to="body">
      <div
        v-if="pendingCrawlData"
        class="fixed inset-0 z-[130] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
        @click.self="keepManualData"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
        >
          <h3 class="text-base font-bold text-primary-700">
            اطلاعات جدید از لینک پیدا شد
          </h3>
          <p class="mt-2 text-xs leading-6 text-primary-400">
            می‌خوای اطلاعاتی که وارد کردی بمونه؟ یا ما از لینکی که دادی برات بیاریمش؟
          </p>

          <div class="mt-3 flex items-center gap-3 rounded-2xl border border-box-300 bg-background-secondary p-2.5">
            <img
              v-if="pendingCrawlData.imageUrl"
              :src="pendingCrawlData.imageUrl"
              alt=""
              class="h-12 w-12 shrink-0 rounded-xl bg-box-secondary object-cover"
            />
            <div class="min-w-0 flex-1">
              <p v-if="pendingCrawlData.title" class="truncate text-xs font-semibold text-primary-700">
                {{ pendingCrawlData.title }}
              </p>
              <p v-if="pendingCrawlData.priceTomans && pendingCrawlData.priceTomans > 0" class="mt-0.5 text-[11px] font-medium text-accent-500">
                {{ formatPrice(pendingCrawlData.priceTomans) }} تومان
              </p>
            </div>
          </div>

          <div class="mt-5 flex gap-2.5">
            <button
              type="button"
              class="flex-1 cursor-pointer rounded-full bg-accent-500 py-2.5 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95"
              @click="confirmReplaceWithCrawledData"
            >
              از لینک بگیر
            </button>
            <button
              type="button"
              class="flex-1 cursor-pointer rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="keepManualData"
            >
              دستی وارد می‌کنم
            </button>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>
