<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconDownload from '~icons/mdi/download-outline';
import IconShareIos from '~icons/mdi/export-variant';

const route = useRoute();
const { canShowBanner, canPromptNative, showIosGuide, promptInstall, dismiss } =
  usePwaInstall();

const isAuthRoute = computed(
  () => route.path === '/login' || route.path === '/register'
);

const bottomStyle = computed(() => ({
  bottom: isAuthRoute.value
    ? 'calc(env(safe-area-inset-bottom, 0px) + 1rem)'
    : 'calc(env(safe-area-inset-bottom, 0px) + 5.5rem)',
}));
</script>

<template>
  <Transition
    enter-active-class="transition duration-200 ease-out"
    enter-from-class="translate-y-4 opacity-0"
    enter-to-class="translate-y-0 opacity-100"
    leave-active-class="transition duration-150 ease-in"
    leave-from-class="translate-y-0 opacity-100"
    leave-to-class="translate-y-4 opacity-0"
  >
    <div
      v-if="canShowBanner"
      class="pointer-events-none fixed inset-x-0 z-40 flex justify-center px-4"
      :style="bottomStyle"
    >
      <div
        class="pointer-events-auto flex w-full max-w-md items-center gap-3 rounded-2xl border border-box-300 bg-box-primary/95 p-3 shadow-[0_10px_30px_rgba(0,0,0,0.14)] backdrop-blur-md"
        role="region"
        aria-label="نصب اپلیکیشن چیکادو"
      >
        <img
          src="/icon-192.png"
          alt="چیکادو"
          class="h-11 w-11 flex-shrink-0 rounded-xl border border-box-300 bg-white p-1 object-contain"
        />

        <div class="min-w-0 flex-1 text-right">
          <p class="text-sm font-bold text-primary-500">نصب اپلیکیشن چیکادو</p>
          <p v-if="canPromptNative" class="mt-0.5 text-xs text-primary-350">
            دسترسی سریع‌تر از صفحه اصلی گوشی
          </p>
          <p v-else-if="showIosGuide" class="mt-0.5 text-xs leading-5 text-primary-350">
            دکمه
            <IconShareIos class="mx-0.5 inline h-4 w-4 align-text-bottom text-accent-500" />
            را بزنید و گزینه
            <span class="font-semibold text-primary-500">Add to Home Screen</span>
            را انتخاب کنید.
          </p>
        </div>

        <button
          v-if="canPromptNative"
          type="button"
          class="flex flex-shrink-0 items-center gap-1.5 rounded-xl bg-accent-500 px-3 py-2 text-xs font-bold text-white shadow-sm transition hover:opacity-90 active:scale-95"
          @click="promptInstall"
        >
          <IconDownload class="h-4 w-4" />
          <span>نصب</span>
        </button>

        <button
          type="button"
          class="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-full text-primary-350 transition hover:bg-box-secondary hover:text-primary-500"
          aria-label="بستن"
          @click="dismiss"
        >
          <IconClose class="h-4 w-4" />
        </button>
      </div>
    </div>
  </Transition>
</template>
