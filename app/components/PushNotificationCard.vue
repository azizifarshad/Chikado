<script lang="ts" setup>
import IconBellRing from '~icons/mdi/bell-ring-outline';
import IconCheckCircle from '~icons/mdi/check-circle-outline';
import IconExportIos from '~icons/mdi/export-variant';

const {
  supported,
  permission,
  isSubscribed,
  needsIosInstall,
  busy,
  refreshPushState,
  enablePush,
  disablePush,
} = usePushNotifications();

onMounted(() => {
  void refreshPushState();
});
</script>

<template>
  <ClientOnly>
    <div
      class="mb-4 rounded-2xl border border-box-300 bg-box-primary p-4 shadow-sm"
    >
      <div v-if="needsIosInstall" class="flex items-start gap-3">
        <div
          class="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-full bg-accent-500/15 text-accent-500"
        >
          <IconBellRing class="h-5 w-5" />
        </div>
        <div class="min-w-0 flex-1">
          <p class="text-xs font-bold text-primary-700">
            فعال‌سازی زنگ و اعلان روی آیفون (iOS)
          </p>
          <p class="mt-1 text-xs leading-6 text-primary-400">
            برای دریافت اعلان با صدا حتی وقتی اپ بسته است، ابتدا دکمه
            <IconExportIos class="mx-0.5 inline h-4 w-4 align-text-bottom text-accent-500" />
            را بزنید و گزینه <span class="font-semibold text-primary-700">Add to Home Screen</span>
            را انتخاب کنید، سپس از آیکون روی صفحه اصلی وارد شوید.
          </p>
        </div>
      </div>

      <div v-else-if="isSubscribed" class="flex items-center justify-between gap-3">
        <div class="flex items-center gap-2.5 min-w-0">
          <div
            class="flex h-9 w-9 flex-shrink-0 items-center justify-center rounded-full bg-emerald-500/15 text-emerald-500"
          >
            <IconCheckCircle class="h-5 w-5" />
          </div>
          <div class="min-w-0">
            <p class="text-xs font-bold text-primary-700">اعلان و زنگ گوشی فعال است</p>
            <p class="mt-0.5 text-[11px] text-primary-400">
              درخواست‌ها و یادآورهای تولد و مراسم روی گوشی شما زنگ می‌خورند.
            </p>
          </div>
        </div>
        <button
          type="button"
          :disabled="busy"
          class="flex-shrink-0 cursor-pointer rounded-full border border-box-300 bg-box-secondary px-3 py-1.5 text-[11px] font-medium text-primary-500 transition hover:bg-box-tertiary disabled:opacity-50"
          @click="disablePush"
        >
          غیرفعال کردن
        </button>
      </div>

      <div v-else-if="permission === 'denied'" class="flex items-start gap-3">
        <div
          class="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-full bg-red-500/15 text-red-500"
        >
          <IconBellRing class="h-5 w-5" />
        </div>
        <div class="min-w-0 flex-1">
          <p class="text-xs font-bold text-primary-700">دسترسی اعلان در مرورگر مسدود است</p>
          <p class="mt-1 text-[11px] leading-5 text-primary-400">
            برای دریافت اعلان با صدا روی گوشی، از تنظیمات سایت در مرورگر اجازه اعلان (Notifications) را روشن کنید.
          </p>
        </div>
      </div>

      <div v-else-if="supported" class="flex items-center justify-between gap-3">
        <div class="flex items-center gap-2.5 min-w-0">
          <div
            class="flex h-10 w-10 flex-shrink-0 items-center justify-center rounded-full bg-accent-500/15 text-accent-500"
          >
            <IconBellRing class="h-5 w-5" />
          </div>
          <div class="min-w-0">
            <p class="text-xs font-bold text-primary-700">دریافت اعلان و زنگ روی گوشی</p>
            <p class="mt-0.5 text-[11px] leading-5 text-primary-400">
              حتی وقتی برنامه بسته است، درخواست دوستی و یادآورهای ۱۰، ۷ و ۱ روز قبل با صدای گوشی برایت می‌آید.
            </p>
          </div>
        </div>
        <button
          type="button"
          :disabled="busy"
          class="flex-shrink-0 cursor-pointer rounded-full bg-accent-500 px-3.5 py-2 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:opacity-50"
          @click="enablePush"
        >
          {{ busy ? 'در حال فعال‌سازی...' : 'فعال‌سازی' }}
        </button>
      </div>
    </div>
  </ClientOnly>
</template>
