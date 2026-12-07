<script lang="ts" setup>
import { computed, nextTick, onBeforeUnmount, ref, watch } from 'vue';
import { CircleStencil, Cropper, RectangleStencil } from 'vue-advanced-cropper';
import 'vue-advanced-cropper/dist/style.css';
import 'vue-advanced-cropper/dist/theme.compact.css';

import IconClose from '~icons/mdi/close';
import IconCheck from '~icons/mdi/check';
import IconZoomIn from '~icons/mdi/magnify-plus-outline';
import IconZoomOut from '~icons/mdi/magnify-minus-outline';
import IconRotateLeft from '~icons/mdi/rotate-left';
import IconRotateRight from '~icons/mdi/rotate-right';
import IconFlipHorizontal from '~icons/mdi/flip-horizontal';
import IconFlipVertical from '~icons/mdi/flip-vertical';
import IconRestore from '~icons/mdi/restore';

import {
  exportCanvasToImageFile,
  type ImageCropMode,
} from '~/utils/imageEditor';

type AspectPresetKey = 'free' | '1:1' | '3:4' | '4:5';

const WISHLIST_ASPECT_PRESETS: Array<{
  key: AspectPresetKey;
  label: string;
  ratio?: number;
}> = [
  { key: 'free', label: 'آزاد' },
  { key: '1:1', label: '۱:۱', ratio: 1 },
  { key: '3:4', label: '۳:۴', ratio: 3 / 4 },
  { key: '4:5', label: '۴:۵', ratio: 4 / 5 },
];

const MODE_CONFIG: Record<
  ImageCropMode,
  {
    title: string;
    aspectRatio?: number;
    maxWidth: number;
    maxHeight: number;
  }
> = {
  avatar: {
    title: 'برش تصویر پروفایل',
    aspectRatio: 1,
    maxWidth: 720,
    maxHeight: 720,
  },
  cover: {
    title: 'برش تصویر کاور',
    aspectRatio: 16 / 9,
    maxWidth: 1440,
    maxHeight: 810,
  },
  wishlist: {
    title: 'ویرایش و برش تصویر کادو',
    maxWidth: 1200,
    maxHeight: 1200,
  },
};

const props = defineProps<{
  open: boolean;
  mode: ImageCropMode;
  src: string;
  fileName?: string;
  isGif?: boolean;
  wasConvertedFromHeic?: boolean;
}>();

const emit = defineEmits<{
  cancel: [];
  confirm: [file: File];
  skip: [];
}>();

const cropperRef = ref<InstanceType<typeof Cropper> | null>(null);
const cropperKey = ref(0);
const selectedPreset = ref<AspectPresetKey>('free');
const isLoadingImage = ref(true);
const isExporting = ref(false);
const loadError = ref('');
const exportError = ref('');
let loadTimeoutId: ReturnType<typeof setTimeout> | null = null;

const CROP_IMAGE_LOAD_TIMEOUT_MS = 15_000;

function clearLoadTimer() {
  if (loadTimeoutId !== null) {
    clearTimeout(loadTimeoutId);
    loadTimeoutId = null;
  }
}

function startLoadTimer() {
  clearLoadTimer();
  if (!import.meta.client) return;
  loadTimeoutId = setTimeout(() => {
    if (!isLoadingImage.value) return;
    isLoadingImage.value = false;
    loadError.value =
      typeof navigator !== 'undefined' && navigator.onLine === false
        ? 'اتصال اینترنت شما قطع است و تصویر بارگذاری نشد.'
        : 'بارگذاری تصویر بیش از حد طول کشید. لطفاً اتصال اینترنت را بررسی کرده و دوباره تلاش کنید.';
  }, CROP_IMAGE_LOAD_TIMEOUT_MS);
}

const modalTitle = computed(() => MODE_CONFIG[props.mode].title);

const activeStencilComponent = computed(() =>
  props.mode === 'avatar' ? CircleStencil : RectangleStencil
);

const activeAspectRatio = computed(() => {
  if (props.mode !== 'wishlist') {
    return MODE_CONFIG[props.mode].aspectRatio;
  }
  return WISHLIST_ASPECT_PRESETS.find((p) => p.key === selectedPreset.value)?.ratio;
});

const stencilProps = computed(() =>
  activeAspectRatio.value !== undefined
    ? { aspectRatio: activeAspectRatio.value }
    : {}
);

const canvasConstraints = computed(() => ({
  maxWidth: MODE_CONFIG[props.mode].maxWidth,
  maxHeight: MODE_CONFIG[props.mode].maxHeight,
}));

watch(
  () => [props.open, props.src, props.mode] as const,
  ([isOpen]) => {
    if (!isOpen) {
      clearLoadTimer();
      return;
    }
    selectedPreset.value = 'free';
    isLoadingImage.value = true;
    isExporting.value = false;
    loadError.value = '';
    exportError.value = '';
    cropperKey.value += 1;
    startLoadTimer();
  },
  { immediate: true }
);

onBeforeUnmount(() => {
  clearLoadTimer();
});

async function selectWishlistPreset(key: AspectPresetKey) {
  if (selectedPreset.value === key) return;
  selectedPreset.value = key;
  const ratio = WISHLIST_ASPECT_PRESETS.find((p) => p.key === key)?.ratio;
  await nextTick();
  cropperRef.value?.setCoordinates(({ coordinates, imageSize }) => {
    if (!ratio) {
      return {
        width: imageSize.width * 0.88,
        height: imageSize.height * 0.88,
        left: imageSize.width * 0.06,
        top: imageSize.height * 0.06,
      };
    }

    const centerX = coordinates.left + coordinates.width / 2;
    const centerY = coordinates.top + coordinates.height / 2;
    const baseSide = Math.min(imageSize.width, imageSize.height) * 0.85;
    let width = ratio >= 1 ? baseSide : baseSide * ratio;
    let height = ratio >= 1 ? baseSide / ratio : baseSide;

    if (width > imageSize.width) {
      width = imageSize.width;
      height = width / ratio;
    }
    if (height > imageSize.height) {
      height = imageSize.height;
      width = height * ratio;
    }

    return {
      width,
      height,
      left: Math.max(0, Math.min(imageSize.width - width, centerX - width / 2)),
      top: Math.max(0, Math.min(imageSize.height - height, centerY - height / 2)),
    };
  });
}

function handleReady() {
  clearLoadTimer();
  isLoadingImage.value = false;
  loadError.value = '';
}

function handleImageError() {
  clearLoadTimer();
  isLoadingImage.value = false;
  loadError.value =
    import.meta.client && typeof navigator !== 'undefined' && navigator.onLine === false
      ? 'اتصال اینترنت قطع است و تصویر باز نشد. لطفاً اینترنت را بررسی کنید.'
      : 'امکان بارگذاری این تصویر در ویرایشگر وجود نداشت. لطفاً اینترنت را بررسی کنید یا تصویر دیگری انتخاب نمایید.';
}

function retryLoad() {
  exportError.value = '';
  loadError.value = '';
  isLoadingImage.value = true;
  cropperKey.value += 1;
  startLoadTimer();
}

function zoomBy(factor: number) {
  if (isLoadingImage.value || loadError.value) return;
  cropperRef.value?.zoom(factor);
}

function rotateBy(angle: number) {
  if (isLoadingImage.value || loadError.value) return;
  cropperRef.value?.rotate(angle);
}

function flipImage(horizontal: boolean, vertical: boolean) {
  if (isLoadingImage.value || loadError.value) return;
  cropperRef.value?.flip(horizontal, vertical);
}

function resetEdits() {
  exportError.value = '';
  if (props.mode === 'wishlist') {
    selectedPreset.value = 'free';
  }
  if (loadError.value) {
    isLoadingImage.value = true;
    loadError.value = '';
    cropperKey.value += 1;
    return;
  }
  cropperRef.value?.reset();
}

async function handleConfirm() {
  if (isLoadingImage.value || isExporting.value || loadError.value) return;

  const result = cropperRef.value?.getResult();
  if (!result?.canvas) {
    exportError.value = 'تصویر آماده برش نیست. لطفاً دوباره امتحان کنید.';
    return;
  }

  exportError.value = '';
  isExporting.value = true;

  try {
    const file = await exportCanvasToImageFile(
      result.canvas,
      props.fileName || 'image'
    );
    emit('confirm', file);
  } catch (err: unknown) {
    exportError.value =
      err instanceof Error ? err.message : 'آماده‌سازی تصویر برش‌خورده ناموفق بود.';
  } finally {
    isExporting.value = false;
  }
}
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <div
        v-if="open"
        class="fixed inset-0 z-[130] flex items-end justify-center bg-black/70 p-0 backdrop-blur-sm sm:items-center sm:p-4"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          :aria-label="modalTitle"
          class="flex max-h-[94dvh] w-full flex-col overflow-hidden rounded-t-[28px] border border-box-300 bg-background-secondary shadow-2xl sm:max-w-xl sm:rounded-[28px]"
        >
          <!-- Header -->
          <header class="flex shrink-0 items-center justify-between gap-2 border-b border-box-300 bg-box-primary px-4 py-3.5">
            <button
              type="button"
              :disabled="isExporting"
              class="flex h-9 items-center gap-1 rounded-full bg-box-secondary px-3 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
              @click="emit('cancel')"
            >
              <IconClose class="h-4 w-4" />
              <span>لغو</span>
            </button>

            <div class="flex flex-col items-center text-center">
              <h2 class="text-sm font-bold text-primary-700">{{ modalTitle }}</h2>
              <span
                v-if="wasConvertedFromHeic"
                class="mt-0.5 rounded-full bg-accent-500/15 px-2 py-0.5 text-[10px] font-medium text-accent-500"
              >
                تبدیل‌شده از HEIC
              </span>
            </div>

            <button
              type="button"
              :disabled="isLoadingImage || isExporting || Boolean(loadError)"
              class="flex h-9 items-center gap-1 rounded-full bg-accent-500 px-4 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
              @click="handleConfirm"
            >
              <IconCheck class="h-4 w-4" />
              <span>{{ isExporting ? 'در حال پردازش...' : 'تایید' }}</span>
            </button>
          </header>

          <!-- GIF hint -->
          <div
            v-if="isGif"
            class="flex flex-wrap items-center justify-between gap-2 border-b border-box-300 bg-box-secondary px-4 py-2 text-[11px] text-primary-500"
          >
            <span>برش، انیمیشن GIF را ثابت می‌کند. برای حفظ حرکت می‌توانید بدون برش ثبت کنید.</span>
            <button
              type="button"
              :disabled="isExporting"
              class="rounded-full border border-accent-500/40 bg-accent-500/10 px-3 py-1 font-semibold text-accent-500 transition hover:bg-accent-500/20 active:scale-95 disabled:opacity-50"
              @click="emit('skip')"
            >
              ثبت بدون برش
            </button>
          </div>

          <!-- Cropper Canvas -->
          <div
            dir="ltr"
            class="relative flex h-[42dvh] min-h-[240px] max-h-[430px] w-full items-center justify-center overflow-hidden bg-[#0b0b0d]"
          >
            <Cropper
              v-if="src"
              :key="cropperKey"
              ref="cropperRef"
              class="h-full w-full"
              :src="src"
              :stencil-component="activeStencilComponent"
              :stencil-props="stencilProps"
              :canvas="canvasConstraints"
              image-restriction="fit-area"
              :check-orientation="false"
              :auto-zoom="true"
              :transitions="false"
              :transition-time="0"
              :debounce="150"
              @ready="handleReady"
              @error="handleImageError"
            />

            <div
              v-if="isLoadingImage && !loadError"
              dir="rtl"
              class="pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-2 bg-black/55 text-white"
            >
              <div class="h-8 w-8 animate-spin rounded-full border-3 border-white/25 border-t-white" />
              <span class="text-xs">در حال آماده‌سازی تصویر...</span>
            </div>

            <div
              v-if="loadError"
              dir="rtl"
              class="absolute inset-0 flex flex-col items-center justify-center gap-3 bg-black/80 p-5 text-center text-white"
            >
              <p class="max-w-xs text-sm leading-6 font-medium text-red-400">{{ loadError }}</p>
              <button
                type="button"
                class="cursor-pointer rounded-full bg-accent-500 px-4 py-2 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95"
                @click="retryLoad"
              >
                تلاش مجدد
              </button>
            </div>
          </div>

          <!-- Controls -->
          <div class="flex flex-col gap-3 border-t border-box-300 bg-box-primary px-4 py-3.5">
            <!-- Wishlist aspect ratio presets -->
            <div
              v-if="mode === 'wishlist'"
              class="flex flex-wrap items-center justify-center gap-2"
            >
              <button
                v-for="preset in WISHLIST_ASPECT_PRESETS"
                :key="preset.key"
                type="button"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="rounded-full border px-3 py-1 text-xs font-medium transition active:scale-95 disabled:opacity-50"
                :class="
                  selectedPreset === preset.key
                    ? 'border-accent-500 bg-accent-500 text-white'
                    : 'border-box-300 bg-box-secondary text-primary-600 hover:bg-box-tertiary'
                "
                @click="selectWishlistPreset(preset.key)"
              >
                {{ preset.label }}
              </button>
            </div>

            <!-- Standard transform toolbar -->
            <div class="flex flex-wrap items-center justify-center gap-2">
              <button
                type="button"
                title="بزرگ‌نمایی"
                aria-label="بزرگ‌نمایی"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="zoomBy(1.18)"
              >
                <IconZoomIn class="h-4 w-4" />
              </button>

              <button
                type="button"
                title="کوچک‌نمایی"
                aria-label="کوچک‌نمایی"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="zoomBy(0.85)"
              >
                <IconZoomOut class="h-4 w-4" />
              </button>

              <span class="mx-0.5 h-5 w-px bg-box-300" />

              <button
                type="button"
                title="چرخش به چپ"
                aria-label="چرخش به چپ"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="rotateBy(-90)"
              >
                <IconRotateLeft class="h-4 w-4" />
              </button>

              <button
                type="button"
                title="چرخش به راست"
                aria-label="چرخش به راست"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="rotateBy(90)"
              >
                <IconRotateRight class="h-4 w-4" />
              </button>

              <span class="mx-0.5 h-5 w-px bg-box-300" />

              <button
                type="button"
                title="قرینه افقی"
                aria-label="قرینه افقی"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="flipImage(true, false)"
              >
                <IconFlipHorizontal class="h-4 w-4" />
              </button>

              <button
                type="button"
                title="قرینه عمودی"
                aria-label="قرینه عمودی"
                :disabled="isLoadingImage || Boolean(loadError) || isExporting"
                class="flex h-9 w-9 items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-600 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-40"
                @click="flipImage(false, true)"
              >
                <IconFlipVertical class="h-4 w-4" />
              </button>

              <span class="mx-0.5 h-5 w-px bg-box-300" />

              <button
                type="button"
                title="بازنشانی"
                aria-label="بازنشانی"
                :disabled="Boolean(loadError) || isExporting"
                class="flex h-9 items-center gap-1 rounded-full border border-box-300 bg-box-secondary px-3 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-40"
                @click="resetEdits"
              >
                <IconRestore class="h-4 w-4" />
                <span>بازنشانی</span>
              </button>
            </div>

            <p v-if="exportError" class="text-center text-xs text-red-500">
              {{ exportError }}
            </p>
          </div>
        </div>
      </div>
    </Teleport>
  </ClientOnly>
</template>
