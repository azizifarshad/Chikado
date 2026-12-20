<script lang="ts" setup>
import type { Component } from 'vue';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconAndroid from '~icons/mdi/android';
import IconApple from '~icons/mdi/apple';
import IconArrowLeft from '~icons/mdi/arrow-left';
import IconCalendar from '~icons/mdi/calendar-blank-outline';
import IconCheckCircle from '~icons/mdi/check-circle-outline';
import IconContacts from '~icons/mdi/contacts-outline';
import IconDownload from '~icons/mdi/download-outline';
import IconGift from '~icons/mdi/gift-outline';
import IconHeart from '~icons/mdi/heart-outline';
import IconLink from '~icons/mdi/link-variant';
import IconPalette from '~icons/mdi/palette-outline';
import IconShareIos from '~icons/mdi/export-variant';
import IconShieldLock from '~icons/mdi/shield-lock-outline';
import IconSparkles from '~icons/mdi/star-four-points-outline';
import IconWeb from '~icons/mdi/cellphone-link';
import type { AboutFeatureIconName, AboutPageData } from '~~/shared/types';

useHead({
  title: 'چیکادو | پلتفرم هوشمند لیست کادو، تولد و مناسبت‌ها',
  meta: [
    {
      name: 'description',
      content:
        'فهرست هدیه‌های دلخواهت رو بساز، دوستات رو دنبال کن، یادآوری تولدها رو بگیر و کادوها رو مخفیانه رزرو کن.',
    },
  ],
});

const auth = useAuth();
const notify = useNotify();
const { canPromptNative, isIos, isInstalled, promptInstall } = usePwaInstall();

const { data: fetchedAbout } = await useFetch<AboutPageData>('/api/about');

const fallbackAbout: AboutPageData = {
  badge: '✦ پلتفرم هوشمند لیست کادو، تولد و مناسبت‌ها',
  title: 'دیگه نپرس «چی کادو بخرم؟»',
  highlight: 'همونی رو هدیه بده که واقعاً خوشحالش می‌کنه',
  subtitle:
    'چیکادو کمک می‌کنه فهرست کادوهای دلخواهت رو بسازی، برای تولدها و سالگردهای دوستانت به‌موقع یادآوری بگیری و هدیه‌ها رو مخفیانه رزرو کنی تا هم کادوی تکراری خریده نشه و هم هیجان سورپرایز حفظ بشه.',
  steps: [
    {
      id: 's1',
      number: '۱',
      title: 'لیست کادوهات رو بساز',
      desc: 'نام، قیمت و تصویر هدیه رو بنویس یا فقط لینک فروشگاه رو وارد کن تا عنوان، عکس و قیمت حدودی خودکار تکمیل بشن.',
    },
    {
      id: 's2',
      number: '۲',
      title: 'حریم خصوصی رو خودت انتخاب کن',
      desc: 'می‌تونی لیستت رو فقط برای دنبال‌کننده‌ها بذاری، آیتم‌های ویژه رو برای «دوستای خاص» جدا کنی یا لیست اصلی رو با یک لینک عمومی کنی.',
    },
    {
      id: 's3',
      number: '۳',
      title: 'مخفیانه رزرو کن و هدیه بده',
      desc: 'دوستانت هدیه‌ای که می‌خوان بخرن رو با تاریخ اهدای مشخص رزرو می‌کنن تا تکراری نشه، ولی تو اصلاً متوجه نمی‌شی چی رزرو شده!',
    },
  ],
  features: [
    {
      id: 'f1',
      title: 'دریافت هوشمند مشخصات از لینک',
      desc: 'لینک کادو رو از دیجی‌کالا، سایت‌های فروشگاهی یا صفحات دیگر وارد کن تا عکس، عنوان و قیمت خودکار پیشنهاد داده بشه.',
      iconName: 'link',
    },
    {
      id: 'f2',
      title: 'رزرو تک‌نفره و کاملاً مخفی',
      desc: 'وقتی کسی هدیه‌ای رو رزرو می‌کنه، بقیه می‌بینن که رزرو شده اما صاحب لیست تا روز هدیه هیچ سرنخی نمی‌بینه.',
      iconName: 'shield-lock',
    },
    {
      id: 'f3',
      title: 'لیست عمومی و «دوستای خاص»',
      desc: 'در کنار لیست خصوصی دنبال‌کننده‌ها، لیست جداگانه دوستای خاص بساز یا در صورت تمایل لیست اصلی رو عمومی کن.',
      iconName: 'account-group',
    },
    {
      id: 'f4',
      title: 'تقویم شمسی و یادآور خودکار',
      desc: 'تاریخ تولد دوستان و مناسبت‌های شخصی رو نگه دار و ۱۰ روز، یک هفته، یک روز قبل و همان روز با اعلان باخبر شو.',
      iconName: 'calendar',
    },
    {
      id: 'f5',
      title: 'پیدا کردن دوستان و دعوت پیامکی',
      desc: 'دوستانت رو با نام کاربری پیدا کن یا از لیست مخاطبین گوشی دوستانی که هنوز عضو نیستن رو به چیکادو دعوت کن.',
      iconName: 'contacts',
    },
    {
      id: 'f6',
      title: 'تجربه سریع روی موبایل و دسکتاپ',
      desc: 'طراحی فارسی با تم روشن و تاریک، قیمت‌گذاری شفاف به هزار تومان و قابلیت نصب فوری به‌صورت وب‌اپلیکیشن (PWA).',
      iconName: 'palette',
    },
  ],
  visionTitle: 'هدیه دادن بدون حدس و استرس، با لذت واقعی سورپرایز',
  visionDesc:
    'چیکادو ساخته شده تا لحظه‌های تولد، سالگرد و قدردانی بین خانواده و دوستان خاطره‌انگیزتر، دقیق‌تر و صمیمی‌تر بشن.',
};

const about = computed(() => fetchedAbout.value ?? fallbackAbout);

const iconMap: Record<AboutFeatureIconName, Component> = {
  gift: IconGift,
  calendar: IconCalendar,
  heart: IconHeart,
  'account-group': IconAccountGroup,
  link: IconLink,
  'shield-lock': IconShieldLock,
  contacts: IconContacts,
  palette: IconPalette,
};

function getIcon(name: AboutFeatureIconName) {
  return iconMap[name] ?? IconGift;
}

const comingSoonTarget = ref<'android' | 'ios' | null>(null);
const pwaGuideOpen = ref(false);

function handleComingSoon(platform: 'android' | 'ios') {
  comingSoonTarget.value = platform;
  pwaGuideOpen.value = false;
  const label = platform === 'android' ? 'اندروید' : 'iOS';
  notify.info(`نسخه ${label} به‌زودی اضافه می‌شود.`);
}

async function handlePwaClick() {
  comingSoonTarget.value = null;

  if (canPromptNative.value) {
    const installed = await promptInstall();
    if (installed) {
      notify.success('چیکادو با موفقیت روی دستگاه شما نصب شد!');
      pwaGuideOpen.value = false;
      return;
    }
  }

  pwaGuideOpen.value = true;
}

function scrollToDownloads() {
  if (!import.meta.client) return;
  document.getElementById('download-apps')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-28 pt-6 sm:pt-10">
    <div class="mx-auto flex w-full max-w-5xl flex-col gap-12 px-4 sm:gap-16 sm:px-6 lg:px-8">
      <!-- Hero Section -->
      <section
        class="relative overflow-hidden rounded-[2rem] border border-box-300 bg-box-primary p-6 shadow-sm sm:p-10 md:p-12"
      >
        <div
          class="pointer-events-none absolute -top-24 -left-24 h-64 w-64 rounded-full bg-accent-500/10 blur-3xl"
        />
        <div
          class="pointer-events-none absolute -bottom-24 -right-24 h-64 w-64 rounded-full bg-[#286970]/15 blur-3xl"
        />

        <div class="relative flex flex-col items-center text-center">
          <div class="mb-5">
            <BrandLogo variant="stacked" />
          </div>

          <span
            class="inline-flex items-center gap-1.5 rounded-full bg-accent-100 px-4 py-1.5 text-xs font-semibold text-accent-600 dark:bg-accent-950 dark:text-accent-400"
          >
            {{ about.badge }}
          </span>

          <h1 class="mt-5 max-w-3xl text-2xl font-extrabold leading-tight text-primary-700 sm:text-4xl sm:leading-tight">
            {{ about.title }}
            <span class="mt-1.5 block text-accent-500">
              {{ about.highlight }}
            </span>
          </h1>

          <p class="mt-4 max-w-2xl text-sm leading-7 text-primary-400 sm:text-base sm:leading-8">
            {{ about.subtitle }}
          </p>

          <div class="mt-7 flex flex-wrap items-center justify-center gap-3">
            <NuxtLink
              :to="auth.isAuthenticated.value ? '/' : '/register'"
              class="inline-flex items-center gap-2 rounded-full bg-accent-500 px-7 py-3 text-sm font-semibold text-white shadow-md transition hover:bg-accent-600 active:scale-95"
            >
              <span>{{ auth.isAuthenticated.value ? 'ورود به پروفایل من' : 'ساخت رایگان لیست کادو' }}</span>
              <IconArrowLeft class="h-4 w-4" />
            </NuxtLink>

            <button
              type="button"
              class="inline-flex cursor-pointer items-center gap-2 rounded-full border border-box-300 bg-box-secondary px-6 py-3 text-sm font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="scrollToDownloads"
            >
              <IconDownload class="h-4 w-4 text-accent-500" />
              <span>دانلود اپلیکیشن</span>
            </button>

            <NuxtLink
              v-if="!auth.isAuthenticated.value"
              to="/login"
              class="rounded-full px-5 py-3 text-sm font-medium text-primary-500 transition hover:text-accent-500"
            >
              ورود به حساب
            </NuxtLink>
          </div>

          <!-- Highlights Strip -->
          <div class="mt-8 flex flex-wrap items-center justify-center gap-2.5 text-xs text-primary-500">
            <span
              class="inline-flex items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary/80 px-3.5 py-1.5"
            >
              <IconShieldLock class="h-4 w-4 text-[#286970] dark:text-[#5eb9c2]" />
              رزرو مخفیانه ۱۰۰٪ بدون اسپویل
            </span>
            <span
              class="inline-flex items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary/80 px-3.5 py-1.5"
            >
              <IconCalendar class="h-4 w-4 text-accent-500" />
              یادآور هوشمند تولد و مناسبت
            </span>
            <span
              class="inline-flex items-center gap-1.5 rounded-full border border-box-300 bg-box-secondary/80 px-3.5 py-1.5"
            >
              <IconSparkles class="h-4 w-4 text-amber-500" />
              لیست خصوصی، دوستای خاص یا عمومی
            </span>
          </div>
        </div>
      </section>

      <!-- How It Works -->
      <section>
        <div class="text-center">
          <h2 class="text-lg font-bold text-primary-700 sm:text-2xl">چیکادو چطور کار می‌کنه؟</h2>
          <p class="mt-1.5 text-xs text-primary-400 sm:text-sm">
            در کمتر از یک دقیقه فهرست کادو بساز و با عزیزانت به اشتراک بذار
          </p>
        </div>

        <div class="mt-6 grid grid-cols-1 gap-4 md:grid-cols-3 md:gap-5">
          <div
            v-for="step in about.steps"
            :key="step.id"
            class="flex flex-col rounded-3xl border border-box-300 bg-box-primary p-6 shadow-sm"
          >
            <div
              class="flex h-10 w-10 items-center justify-center rounded-2xl bg-accent-500/15 text-base font-extrabold text-accent-500"
            >
              {{ step.number }}
            </div>
            <h3 class="mt-4 text-base font-bold text-primary-700">{{ step.title }}</h3>
            <p class="mt-2 text-xs leading-6 text-primary-400 sm:text-sm">{{ step.desc }}</p>
          </div>
        </div>
      </section>

      <!-- Features Grid -->
      <section>
        <div class="text-center">
          <h2 class="text-lg font-bold text-primary-700 sm:text-2xl">چرا چیکادو؟</h2>
          <p class="mt-1.5 text-xs text-primary-400 sm:text-sm">
            همه ابزارهایی که برای کادو دادنِ دقیق و بی‌دردسر لازم داری
          </p>
        </div>

        <div class="mt-6 grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 sm:gap-5">
          <div
            v-for="f in about.features"
            :key="f.id"
            class="flex flex-col gap-3 rounded-3xl border border-box-300 bg-box-primary p-5 shadow-sm transition hover:shadow-md sm:p-6"
          >
            <div
              class="flex h-12 w-12 items-center justify-center rounded-2xl bg-accent-100 text-accent-500 dark:bg-accent-950"
            >
              <component :is="getIcon(f.iconName)" class="h-6 w-6" />
            </div>

            <div>
              <h3 class="text-base font-bold text-primary-700">{{ f.title }}</h3>
              <p class="mt-1.5 text-xs leading-6 text-primary-400 sm:text-sm">{{ f.desc }}</p>
            </div>
          </div>
        </div>
      </section>

      <!-- App Downloads Section (Android, iOS, Web PWA) -->
      <section
        id="download-apps"
        class="scroll-mt-24 rounded-[2rem] border border-box-300 bg-box-primary p-6 shadow-sm sm:p-8 md:p-10"
      >
        <div class="text-center">
          <span
            class="inline-flex items-center gap-1.5 rounded-full bg-[#286970]/15 px-3.5 py-1 text-xs font-semibold text-[#286970] dark:bg-[#286970]/30 dark:text-[#5eb9c2]"
          >
            <IconDownload class="h-3.5 w-3.5" />
            دانلود برنامه‌ها
          </span>
          <h2 class="mt-3 text-xl font-extrabold text-primary-700 sm:text-2xl">
            چیکادو روی گوشی و دسکتاپ شما
          </h2>
          <p class="mx-auto mt-2 max-w-xl text-xs leading-6 text-primary-400 sm:text-sm">
            نسخه مناسب دستگاه خود را انتخاب کنید. همین حالا می‌توانید از نسخه وب‌اپلیکیشن (PWA) روی
            اندروید، آیفون و کامپیوتر استفاده کنید.
          </p>
        </div>

        <div class="mt-7 grid grid-cols-1 gap-4 md:grid-cols-3 md:gap-5">
          <!-- Web PWA (Available Now) -->
          <div
            class="flex flex-col justify-between rounded-3xl border-2 border-accent-500/40 bg-box-secondary/50 p-5 shadow-sm"
          >
            <div>
              <div class="flex items-center justify-between gap-2">
                <div
                  class="flex h-12 w-12 items-center justify-center rounded-2xl bg-accent-500/15 text-accent-500"
                >
                  <IconWeb class="h-6 w-6" />
                </div>
                <span
                  class="inline-flex items-center gap-1 rounded-full bg-emerald-500/15 px-2.5 py-1 text-[11px] font-semibold text-emerald-600 dark:text-emerald-400"
                >
                  <IconCheckCircle class="h-3.5 w-3.5" />
                  آماده نصب
                </span>
              </div>

              <h3 class="mt-4 text-base font-bold text-primary-700">وب اپلیکیشن (PWA وب)</h3>
              <p class="mt-1.5 text-xs leading-6 text-primary-400">
                نصب مستقیم از مرورگر روی اندروید، آیفون (Safari) و دسکتاپ؛ بدون نیاز به اپ‌استور و
                همیشه به‌روز.
              </p>
            </div>

            <button
              type="button"
              class="mt-5 flex w-full cursor-pointer items-center justify-center gap-2 rounded-full bg-accent-500 px-4 py-2.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
              @click="handlePwaClick"
            >
              <IconDownload class="h-4 w-4" />
              <span>{{ canPromptNative ? 'نصب فوری PWA' : 'نصب / راهنمای نسخه PWA وب' }}</span>
            </button>
          </div>

          <!-- Android App (Coming Soon) -->
          <div
            class="flex flex-col justify-between rounded-3xl border border-box-300 bg-box-secondary/40 p-5"
          >
            <div>
              <div class="flex items-center justify-between gap-2">
                <div
                  class="flex h-12 w-12 items-center justify-center rounded-2xl bg-emerald-500/15 text-emerald-600 dark:text-emerald-400"
                >
                  <IconAndroid class="h-6 w-6" />
                </div>
                <span
                  class="rounded-full bg-box-tertiary px-2.5 py-1 text-[11px] font-semibold text-primary-400"
                >
                  به‌زودی
                </span>
              </div>

              <h3 class="mt-4 text-base font-bold text-primary-700">اپلیکیشن اندروید (Android)</h3>
              <p class="mt-1.5 text-xs leading-6 text-primary-400">
                اپلیکیشن اختصاصی اندروید برای همگام‌سازی خودکار مخاطبین و دریافت اعلان‌های نیتیو روی
                گوشی.
              </p>
            </div>

            <button
              type="button"
              class="mt-5 flex w-full cursor-pointer items-center justify-center gap-2 rounded-full border border-box-300 bg-box-primary px-4 py-2.5 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="handleComingSoon('android')"
            >
              <IconAndroid class="h-4 w-4 text-emerald-600 dark:text-emerald-400" />
              <span>دانلود نسخه اندروید</span>
            </button>
          </div>

          <!-- iOS App (Coming Soon) -->
          <div
            class="flex flex-col justify-between rounded-3xl border border-box-300 bg-box-secondary/40 p-5"
          >
            <div>
              <div class="flex items-center justify-between gap-2">
                <div
                  class="flex h-12 w-12 items-center justify-center rounded-2xl bg-primary-500/10 text-primary-700"
                >
                  <IconApple class="h-6 w-6" />
                </div>
                <span
                  class="rounded-full bg-box-tertiary px-2.5 py-1 text-[11px] font-semibold text-primary-400"
                >
                  به‌زودی
                </span>
              </div>

              <h3 class="mt-4 text-base font-bold text-primary-700">اپلیکیشن آیفون (iOS)</h3>
              <p class="mt-1.5 text-xs leading-6 text-primary-400">
                اپلیکیشن اختصاصی iOS ویژه آیفون و آیپد با پشتیبانی کامل از اعلان‌ها و باز کردن سریع
                لینک‌ها.
              </p>
            </div>

            <button
              type="button"
              class="mt-5 flex w-full cursor-pointer items-center justify-center gap-2 rounded-full border border-box-300 bg-box-primary px-4 py-2.5 text-xs font-semibold text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="handleComingSoon('ios')"
            >
              <IconApple class="h-4 w-4 text-primary-700" />
              <span>دانلود نسخه iOS</span>
            </button>
          </div>
        </div>

        <!-- Inline Feedback Banner: Coming Soon (Android / iOS) -->
        <Transition
          enter-active-class="transition duration-200 ease-out"
          enter-from-class="translate-y-2 opacity-0"
          enter-to-class="translate-y-0 opacity-100"
          leave-active-class="transition duration-150 ease-in"
          leave-from-class="translate-y-0 opacity-100"
          leave-to-class="translate-y-2 opacity-0"
        >
          <div
            v-if="comingSoonTarget"
            role="status"
            class="mt-5 flex flex-col items-start justify-between gap-3 rounded-2xl border border-amber-500/40 bg-amber-500/10 p-4 sm:flex-row sm:items-center"
          >
            <div class="text-xs leading-6 text-primary-700 sm:text-sm">
              <p class="font-bold">
                {{
                  comingSoonTarget === 'android'
                    ? 'نسخه اندروید به‌زودی اضافه می‌شود!'
                    : 'نسخه iOS به‌زودی اضافه می‌شود!'
                }}
              </p>
              <p class="text-xs text-primary-500">
                در حال حاضر می‌توانید بدون نیاز به صبر کردن، از نسخه وب‌اپلیکیشن (PWA) چیکادو روی گوشی
                خود استفاده کنید.
              </p>
            </div>

            <button
              type="button"
              class="flex-shrink-0 cursor-pointer rounded-full bg-accent-500 px-4 py-2 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95"
              @click="handlePwaClick"
            >
              نصب / استفاده از PWA وب
            </button>
          </div>
        </Transition>

        <!-- Inline Feedback Banner: PWA Guide -->
        <Transition
          enter-active-class="transition duration-200 ease-out"
          enter-from-class="translate-y-2 opacity-0"
          enter-to-class="translate-y-0 opacity-100"
          leave-active-class="transition duration-150 ease-in"
          leave-from-class="translate-y-0 opacity-100"
          leave-to-class="translate-y-2 opacity-0"
        >
          <div
            v-if="pwaGuideOpen"
            role="status"
            class="mt-5 flex flex-col items-start justify-between gap-4 rounded-2xl border border-accent-500/40 bg-accent-500/10 p-4 sm:flex-row sm:items-center"
          >
            <div class="text-xs leading-6 text-primary-700">
              <p v-if="isInstalled" class="font-bold">
                چیکادو هم‌اکنون روی این دستگاه نصب است و می‌توانید از آن استفاده کنید.
              </p>
              <template v-else-if="isIos">
                <p class="font-bold">راهنمای نصب PWA روی آیفون و آیپد (Safari):</p>
                <p class="mt-0.5 text-primary-500">
                  ۱. دکمه
                  <IconShareIos class="mx-0.5 inline h-4 w-4 align-text-bottom text-accent-500" />
                  (Share) در پایین سافاری را بزنید ← ۲. گزینه
                  <span class="font-semibold text-primary-700">Add to Home Screen</span>
                  را انتخاب کنید.
                </p>
              </template>
              <template v-else>
                <p class="font-bold">راهنمای نصب سریع PWA وب:</p>
                <p class="mt-0.5 text-primary-500">
                  در مرورگر Chrome یا Edge از منوی بالای صفحه گزینه
                  <span class="font-semibold text-primary-700">Install App / Add to Home Screen</span>
                  را بزنید تا آیکون چیکادو روی گوشی یا دسکتاپ شما اضافه شود.
                </p>
              </template>
            </div>

            <NuxtLink
              :to="auth.isAuthenticated.value ? '/' : '/login'"
              class="flex-shrink-0 rounded-full bg-accent-500 px-4 py-2 text-xs font-semibold text-white transition hover:bg-accent-600 active:scale-95"
            >
              {{ auth.isAuthenticated.value ? 'ورود به چیکادو' : 'ورود / ثبت‌نام در وب‌اپ' }}
            </NuxtLink>
          </div>
        </Transition>
      </section>

      <!-- Bottom Vision CTA Card -->
      <section
        class="rounded-[2rem] border border-box-300 bg-box-primary p-6 text-center shadow-sm sm:p-10"
      >
        <h2 class="text-lg font-bold text-primary-700 sm:text-2xl">
          {{ about.visionTitle }}
        </h2>
        <p class="mx-auto mt-2 max-w-xl text-xs leading-6 text-primary-400 sm:text-sm">
          {{ about.visionDesc }}
        </p>

        <div class="mt-6 flex flex-wrap items-center justify-center gap-3">
          <NuxtLink
            :to="auth.isAuthenticated.value ? '/' : '/register'"
            class="rounded-full bg-accent-500 px-6 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
          >
            {{ auth.isAuthenticated.value ? 'مشاهده پروفایل من' : 'ساخت حساب چیکادو' }}
          </NuxtLink>
          <NuxtLink
            v-if="auth.isAuthenticated.value"
            to="/calendar"
            class="rounded-full border border-box-300 bg-box-secondary px-6 py-2.5 text-sm font-medium text-primary-500 transition hover:bg-box-tertiary active:scale-95"
          >
            تقویم مناسبت‌ها
          </NuxtLink>
          <NuxtLink
            v-else
            to="/login"
            class="rounded-full border border-box-300 bg-box-secondary px-6 py-2.5 text-sm font-medium text-primary-500 transition hover:bg-box-tertiary active:scale-95"
          >
            ورود به حساب
          </NuxtLink>
        </div>
      </section>
    </div>

    <BottomNav />
  </div>
</template>
