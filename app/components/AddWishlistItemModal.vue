<script lang="ts" setup>
import { ref, computed, onBeforeUnmount } from 'vue';

import IconChevronLeft from '~icons/mdi/chevron-left';
import IconDotsHorizontal from '~icons/mdi/dots-horizontal';
import IconImagePlus from '~icons/mdi/image-plus-outline';
import IconLink from '~icons/mdi/link-variant';
import IconClose from '~icons/mdi/close';

const emit = defineEmits<{
  close: [];
}>();

const { addItem, uploadImage } = useWishlist();
const { currentUserId } = useUsers();
const notify = useNotify();

const title = ref('');
const link = ref('');
const note = ref('');
const price = ref<string>('');

const imageFile = ref<File | null>(null);
const imagePreview = ref('');
const fileInput = ref<HTMLInputElement | null>(null);

const errorMessage = ref('');
const isSubmitting = ref(false);

const isFormValid = computed(() => {
  return title.value.trim().length > 0;
});

function openFilePicker() {
  fileInput.value?.click();
}

function handleImageChange(event: Event) {
  const target = event.target as HTMLInputElement;
  const file = target.files?.[0];

  if (!file) return;

  if (!file.type.startsWith('image/')) {
    errorMessage.value = 'لطفاً یک فایل تصویری انتخاب کنید.';
    return;
  }

  if (file.size > 10 * 1024 * 1024) {
    errorMessage.value = 'حجم عکس نباید بیشتر از ۱۰ مگابایت باشد.';
    return;
  }

  errorMessage.value = '';

  if (imagePreview.value) {
    URL.revokeObjectURL(imagePreview.value);
  }

  imageFile.value = file;
  imagePreview.value = URL.createObjectURL(file);
}

function removeImage() {
  if (imagePreview.value) {
    URL.revokeObjectURL(imagePreview.value);
  }

  imageFile.value = null;
  imagePreview.value = '';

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
    let uploadedImageUrl = '/images/wishlist-1.jpg';
    if (imageFile.value) {
      const uploaded = await uploadImage(imageFile.value);
      if (uploaded) {
        uploadedImageUrl = uploaded;
      }
    }

    const parsedPrice = price.value ? Number(price.value) : undefined;
    const ownerId = currentUserId.value;
    if (!ownerId) {
      errorMessage.value = 'ابتدا وارد حساب کاربری شوید.';
      return;
    }

    const created = await addItem(ownerId, {
      title: title.value.trim(),
      link: link.value.trim() || undefined,
      note: note.value.trim() || undefined,
      price: parsedPrice,
      image: uploadedImageUrl,
    });

    if (!created) {
      errorMessage.value = 'ثبت کادو با خطا مواجه شد.';
      return;
    }

    await refreshNuxtData();
    notify.success('کادو با موفقیت به ویش‌لیست اضافه شد');
    emit('close');
  } catch {
    errorMessage.value = 'خطایی در ثبت کادو رخ داد. لطفاً مجدداً تلاش کنید.';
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
  if (imagePreview.value) {
    URL.revokeObjectURL(imagePreview.value);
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
        class="flex shrink-0 items-center justify-between border-b border-box-300 px-5 py-4"
      >
        <button
          type="button"
          aria-label="گزینه‌های بیشتر"
          class="flex h-9 w-9 items-center justify-center rounded-full bg-box-secondary text-primary-700 transition active:scale-90"
        >
          <IconDotsHorizontal class="h-5 w-5" />
        </button>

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
            چیزی که دوستش داری اضافه کن
          </h1>

          <p class="mt-1 text-xs leading-5 text-primary-400">
            علاقه‌مندی‌های خود را با دوستانت به اشتراک بگذار
            تا بتوانند آن‌ها را برایت بخرند.
          </p>
        </section>

        <!-- Form -->
        <form
          class="flex flex-col gap-5"
          @submit.prevent="handleAddItem"
        >
          <!-- Image upload -->
          <div>
            <input
              ref="fileInput"
              type="file"
              accept="image/*"
              class="hidden"
              @change="handleImageChange"
            />

            <!-- Empty image state -->
            <button
              v-if="!imagePreview"
              type="button"
              @click="openFilePicker"
              class="flex h-[168px] w-full flex-col items-center justify-center gap-2 rounded-2xl border border-dashed border-primary-400 bg-box-primary text-primary-400 transition active:scale-[0.99]"
            >
              <IconImagePlus class="h-8 w-8" />

              <span class="text-sm font-medium">
                عکس بارگذاری کنید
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
                class="absolute left-3 top-3 flex h-8 w-8 items-center justify-center rounded-full bg-white/90 text-primary-700 shadow-sm"
              >
                <IconClose class="h-4 w-4" />
              </button>

              <button
                type="button"
                @click="openFilePicker"
                class="absolute bottom-3 right-3 rounded-full bg-white/90 px-3 py-1.5 text-xs font-medium text-primary-700 shadow-sm"
              >
                تغییر عکس
              </button>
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
                type="url"
                dir="ltr"
                placeholder="https://..."
                class="h-full min-w-0 flex-1 bg-transparent text-left text-sm text-primary-500 outline-none placeholder:text-primary-350"
              />
            </div>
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
              قیمت
            </label>

            <div
              class="flex h-12 w-32 items-center rounded-xl border border-box-300 bg-box-primary px-3 focus-within:border-primary-400"
            >
              <input
                id="item-price"
                v-model="price"
                type="number"
                min="0"
                inputmode="numeric"
                placeholder="۴۵۰۰۰"
                class="w-full min-w-0 bg-transparent text-sm text-primary-500 outline-none placeholder:text-primary-350"
              />
            </div>
          </div>

          <!-- Submit -->
          <button
            type="submit"
            :disabled="!isFormValid || isSubmitting"
            class="mt-1 flex h-[52px] w-full items-center justify-center rounded-2xl bg-accent-500 text-sm font-semibold text-white transition active:scale-[0.98] disabled:cursor-not-allowed disabled:opacity-50"
          >
            <span v-if="!isSubmitting">افزودن به ویش‌لیست</span>
            <span v-else class="flex items-center gap-2">
              <svg class="h-4 w-4 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4" />
                <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8z" />
              </svg>
              در حال افزودن...
            </span>
          </button>
        </form>
      </div>
    </div>
  </div>
</template>
