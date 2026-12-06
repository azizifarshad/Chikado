<script lang="ts" setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import IconBellSolid from '~icons/mdi/bell';
import IconBellOutline from '~icons/mdi/bell-outline';
import IconCalendarBlank from '~icons/mdi/calendar-blank-outline';
import IconCalendarMonth from '~icons/mdi/calendar-month-outline';
import IconClock from '~icons/mdi/clock-outline';
import IconCheck from '~icons/mdi/check';
import IconClose from '~icons/mdi/close';
import IconExportIos from '~icons/mdi/export-variant';

const EXCLUDED_ROUTES = new Set(['/login', '/register', '/forget', '/notifications']);

const route = useRoute();
const auth = useAuth();
const {
  supported,
  permission,
  isSubscribed,
  needsIosInstall,
  busy,
  initialized,
  promptDismissed,
  refreshPushState,
  dismissPushPrompt,
  enablePush,
} = usePushNotifications();

const revealReady = ref(false);
const siteHost = ref('chikado.fun');
let revealTimer: ReturnType<typeof setTimeout> | null = null;

function clearRevealTimer() {
  if (revealTimer !== null) {
    clearTimeout(revealTimer);
    revealTimer = null;
  }
}

function scheduleRevealIfNeeded() {
  clearRevealTimer();
  if (!import.meta.client) return;

  if (
    !auth.isAuthenticated.value ||
    EXCLUDED_ROUTES.has(route.path) ||
    !initialized.value ||
    isSubscribed.value ||
    promptDismissed.value ||
    (!supported.value && !needsIosInstall.value)
  ) {
    revealReady.value = false;
    return;
  }

  if (revealReady.value) return;

  revealTimer = setTimeout(() => {
    revealTimer = null;
    revealReady.value = true;
  }, 600);
}

const isVisible = computed(
  () =>
    revealReady.value &&
    auth.isAuthenticated.value &&
    !EXCLUDED_ROUTES.has(route.path) &&
    initialized.value &&
    !isSubscribed.value &&
    !promptDismissed.value &&
    (supported.value || needsIosInstall.value)
);

onMounted(async () => {
  if (import.meta.client) {
    siteHost.value = window.location.host || 'chikado.fun';
  }
  await refreshPushState();
  scheduleRevealIfNeeded();
});

watch(
  () => [
    auth.isAuthenticated.value,
    auth.user.value?.id,
    route.path,
    initialized.value,
    isSubscribed.value,
    promptDismissed.value,
    supported.value,
    needsIosInstall.value,
  ],
  async ([isAuth, userId], prev) => {
    if (!import.meta.client) return;
    if (isAuth && (isAuth !== prev?.[0] || userId !== prev?.[1])) {
      await refreshPushState();
    }
    scheduleRevealIfNeeded();
  }
);

onBeforeUnmount(() => {
  clearRevealTimer();
});

async function handleActivateClick() {
  if (busy.value) return;
  const activated = await enablePush();
  if (activated) {
    revealReady.value = false;
  }
}

function handleDismiss() {
  if (busy.value) return;
  revealReady.value = false;
  dismissPushPrompt();
}
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <Transition
        enter-active-class="transition duration-200 ease-out"
        enter-from-class="opacity-0"
        enter-to-class="opacity-100"
        leave-active-class="transition duration-150 ease-in"
        leave-from-class="opacity-100"
        leave-to-class="opacity-0"
      >
        <div
          v-if="isVisible"
          class="fixed inset-0 z-[120] flex items-center justify-center overflow-y-auto bg-black/50 p-4 backdrop-blur-sm"
          @click.self="handleDismiss"
        >
          <div
            dir="rtl"
            role="dialog"
            aria-modal="true"
            aria-labelledby="push-prompt-title"
            class="my-auto w-full max-w-[400px] rounded-[28px] bg-gradient-to-br from-blue-400 via-box-300 to-accent-500 p-[1.5px] shadow-[0_24px_60px_rgba(0,0,0,0.28)] dark:from-blue-600 dark:via-box-300 dark:to-accent-400"
          >
            <div class="push-poster-surface relative overflow-hidden rounded-[26.5px] px-5 pb-5 pt-6 sm:px-6 sm:pb-6 [--push-glow-teal:rgba(57,142,151,0.16)] [--push-glow-coral:rgba(251,89,69,0.12)] [--push-bg-start:var(--theme-background-primary)] dark:[--push-glow-teal:rgba(40,105,112,0.3)] dark:[--push-glow-coral:rgba(251,89,69,0.16)] dark:[--push-bg-start:var(--theme-box-primary)]">
              <!-- Top-right festive bunting -->
              <svg
                aria-hidden="true"
                viewBox="0 0 110 38"
                class="pointer-events-none absolute right-2 top-1.5 h-8 w-24 opacity-90"
              >
                <path
                  d="M4,4 Q54,22 106,6"
                  fill="none"
                  stroke="currentColor"
                  stroke-opacity="0.25"
                  stroke-width="1"
                  class="text-primary-400"
                />
                <polygon points="16,9 26,11 19,21" fill="#fb5945" />
                <polygon points="34,13 44,15 38,25" fill="#398e97" />
                <polygon points="52,15 62,15 57,26" fill="#5eb9c2" />
                <polygon points="70,14 80,12 76,23" fill="#ff7d68" />
                <polygon points="88,11 98,8 95,19" fill="#398e97" />
                <circle cx="28" cy="28" r="1.6" fill="#398e97" opacity="0.7" />
                <circle cx="67" cy="28" r="1.5" fill="#fb5945" opacity="0.7" />
                <circle cx="96" cy="24" r="1.3" fill="#5eb9c2" opacity="0.7" />
              </svg>

              <!-- Top-left close button & celebratory balloons -->
              <button
                type="button"
                :disabled="busy"
                aria-label="بستن"
                class="absolute left-3.5 top-3.5 z-10 flex h-8 w-8 cursor-pointer items-center justify-center rounded-full border border-box-300 bg-box-primary/90 text-primary-500 shadow-sm transition hover:bg-box-secondary hover:text-primary-700 active:scale-90 disabled:opacity-50"
                @click="handleDismiss"
              >
                <IconClose class="h-4 w-4" />
              </button>

              <svg
                aria-hidden="true"
                viewBox="0 0 64 76"
                class="pointer-events-none absolute left-4 top-12 h-14 w-12 opacity-85"
              >
                <ellipse cx="20" cy="20" rx="11" ry="14" fill="#398e97" fill-opacity="0.16" stroke="#398e97" stroke-width="1.3" />
                <path d="M20,34 C19,46 23,56 19,68" fill="none" stroke="#398e97" stroke-width="1.1" />
                <ellipse cx="42" cy="24" rx="10" ry="13" fill="#fb5945" fill-opacity="0.16" stroke="#fb5945" stroke-width="1.3" />
                <path d="M42,37 C43,48 39,58 41,71" fill="none" stroke="#fb5945" stroke-width="1.1" />
              </svg>

              <!-- Brand two-color calligraphy pill -->
              <div class="relative z-10 flex justify-center">
                <div class="inline-flex items-center justify-center rounded-2xl border border-box-300 bg-box-primary px-5 py-2.5 shadow-sm dark:bg-box-secondary">
                  <img
                    src="/images/wordmark-dual.png"
                    alt="چیکادو"
                    class="h-8 w-auto object-contain sm:h-9"
                    width="120"
                    height="58"
                  />
                </div>
              </div>

              <!-- Center bell + calendar icon card -->
              <div class="relative z-10 mt-4 flex justify-center">
                <div class="relative flex h-16 w-16 items-center justify-center rounded-2xl border border-box-300 bg-box-primary shadow-md dark:bg-box-secondary">
                  <IconBellSolid class="push-bell-ring h-8 w-8 text-accent-500 dark:text-accent-400" />
                  <span
                    class="absolute -bottom-1.5 -left-1.5 flex h-7 w-7 items-center justify-center rounded-lg bg-blue-400 text-white shadow-md ring-2 ring-box-primary dark:bg-blue-600 dark:ring-box-secondary"
                  >
                    <IconCalendarBlank class="h-4 w-4" />
                  </span>
                </div>
              </div>

              <!-- Title & Description -->
              <div class="relative z-10 mt-4 text-center">
                <h2
                  id="push-prompt-title"
                  class="text-lg font-extrabold leading-snug text-primary-700 sm:text-xl"
                >
                  نوتیفیکیشن‌های
                  <span class="inline-flex items-baseline">
                    <span class="text-blue-400 dark:text-blue-200">چی</span><span class="text-accent-500">کادو</span>
                  </span>
                  را فعال کنید!
                </h2>
                <p class="mt-2 text-xs leading-6 text-primary-400 sm:text-[13px]">
                  هرگز تولد دوستان و مناسبت‌های مهمی که در تقویم شخصی خود ثبت کرده‌اید را فراموش نکنید. ما به‌صورت هوشمند و به‌موقع به شما یادآوری می‌کنیم!
                </p>
              </div>

              <!-- 3 Benefit Items -->
              <ul class="relative z-10 mt-4 flex flex-col gap-2.5 text-right">
                <li class="flex items-center gap-3 rounded-2xl border border-box-300 bg-box-primary/90 px-3.5 py-2.5 shadow-sm dark:bg-box-secondary/95">
                  <span class="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-full bg-blue-400/15 text-blue-400 dark:bg-blue-200/15 dark:text-blue-200">
                    <IconCalendarMonth class="h-4 w-4" />
                  </span>
                  <span class="text-xs font-medium text-primary-600">
                    یادآوری خودکار تولد دوستان و عزیزان
                  </span>
                </li>

                <li class="flex items-center gap-3 rounded-2xl border border-box-300 bg-box-primary/90 px-3.5 py-2.5 shadow-sm dark:bg-box-secondary/95">
                  <span class="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-full bg-accent-500/15 text-accent-500">
                    <IconClock class="h-4 w-4" />
                  </span>
                  <span class="text-xs font-medium text-primary-600">
                    هشدار به‌موقع برای مناسبت‌های ثبت‌شده در تقویم شما
                  </span>
                </li>

                <li class="flex items-center gap-3 rounded-2xl border border-box-300 bg-box-primary/90 px-3.5 py-2.5 shadow-sm dark:bg-box-secondary/95">
                  <span class="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-full bg-blue-400/15 text-blue-400 dark:bg-blue-200/15 dark:text-blue-200">
                    <IconCheck class="h-4 w-4" />
                  </span>
                  <span class="text-xs font-medium text-primary-600">
                    فعال‌سازی آنی تنها با یک کلیک و بدون دردسر
                  </span>
                </li>
              </ul>

              <!-- Blocked / iOS state notice -->
              <div
                v-if="permission === 'denied'"
                class="relative z-10 mt-3.5 rounded-2xl border border-red-500/35 bg-red-500/10 px-3.5 py-2.5 text-right"
              >
                <p class="text-xs font-bold text-red-600 dark:text-red-300">
                  دسترسی نوتیفیکیشن در مرورگر مسدود است!
                </p>
                <p class="mt-1 text-[11px] leading-5 text-primary-500">
                  برای فعال‌سازی، روی آیکون قفل یا تنظیمات کنار آدرس سایت (<span dir="ltr">{{ siteHost }}</span>) کلیک کنید و گزینه Notifications را روی Allow قرار دهید.
                </p>
              </div>

              <div
                v-else-if="needsIosInstall"
                class="relative z-10 mt-3.5 rounded-2xl border border-accent-500/35 bg-accent-500/10 px-3.5 py-2.5 text-right"
              >
                <p class="text-xs font-bold text-accent-600 dark:text-accent-500">
                  نصب وب‌اپ برای اعلان‌های آیفون (iOS)
                </p>
                <p class="mt-1 text-[11px] leading-5 text-primary-500">
                  برای دریافت یادآور حتی هنگام بسته بودن مرورگر، ابتدا دکمه
                  <IconExportIos class="mx-0.5 inline h-4 w-4 align-text-bottom text-accent-500" />
                  را بزنید و گزینه <span class="font-semibold text-primary-700">Add to Home Screen</span> را انتخاب کنید.
                </p>
              </div>

              <!-- Action CTA -->
              <div class="relative z-10 mt-4">
                <button
                  v-if="!needsIosInstall"
                  type="button"
                  :disabled="busy"
                  class="flex w-full cursor-pointer items-center justify-center gap-2 rounded-2xl bg-accent-500 px-4 py-3.5 text-sm font-bold text-white shadow-[0_10px_24px_rgba(251,89,69,0.28)] transition hover:bg-accent-600 active:scale-[0.98] disabled:cursor-not-allowed disabled:opacity-60 dark:bg-accent-400 dark:hover:bg-accent-350"
                  @click="handleActivateClick"
                >
                  <IconBellOutline class="h-5 w-5" />
                  <span>{{ busy ? 'در حال فعال‌سازی...' : 'فعال‌سازی خودکار نوتیفیکیشن' }}</span>
                </button>

                <button
                  v-else
                  type="button"
                  class="flex w-full cursor-pointer items-center justify-center gap-2 rounded-2xl bg-accent-500 px-4 py-3.5 text-sm font-bold text-white shadow-[0_10px_24px_rgba(251,89,69,0.28)] transition hover:bg-accent-600 active:scale-[0.98] dark:bg-accent-400 dark:hover:bg-accent-350"
                  @click="handleDismiss"
                >
                  <span>متوجه شدم</span>
                </button>

                <button
                  v-if="!needsIosInstall"
                  type="button"
                  :disabled="busy"
                  class="mt-2.5 w-full cursor-pointer py-1.5 text-center text-xs font-medium text-primary-400 transition hover:text-primary-700 disabled:opacity-50"
                  @click="handleDismiss"
                >
                  الان نه، شاید بعداً
                </button>
              </div>
            </div>
          </div>
        </div>
      </Transition>
    </Teleport>
  </ClientOnly>
</template>

<style scoped>
.push-poster-surface {
  background-color: var(--theme-background-secondary);
  background-image:
    radial-gradient(circle at 92% 4%, var(--push-glow-teal) 0%, transparent 48%),
    radial-gradient(circle at 8% 92%, var(--push-glow-coral) 0%, transparent 48%),
    linear-gradient(155deg, var(--push-bg-start) 0%, var(--theme-background-secondary) 100%);
}

.push-bell-ring {
  transform-origin: 50% 18%;
  animation: push-bell-wiggle 2.6s ease-in-out infinite;
}

@keyframes push-bell-wiggle {
  0%,
  46%,
  100% {
    transform: rotate(0deg);
  }
  6% {
    transform: rotate(11deg);
  }
  13% {
    transform: rotate(-10deg);
  }
  20% {
    transform: rotate(8deg);
  }
  27% {
    transform: rotate(-6deg);
  }
  34% {
    transform: rotate(3.5deg);
  }
  40% {
    transform: rotate(-2deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .push-bell-ring {
    animation: none;
  }
}
</style>
