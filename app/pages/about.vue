<script lang="ts" setup>
import IconGift from '~icons/mdi/gift-outline';
import IconCalendar from '~icons/mdi/calendar-blank-outline';
import IconAccountGroup from '~icons/mdi/account-group-outline';
import IconHeart from '~icons/mdi/heart-outline';
import type { AboutPageData } from '~~/shared/types';

const { data: about, status } = await useFetch<AboutPageData>('/api/about');

const iconMap = {
  gift: IconGift,
  calendar: IconCalendar,
  heart: IconHeart,
  'account-group': IconAccountGroup,
} as const;

function getIcon(name: keyof typeof iconMap) {
  return iconMap[name] ?? IconGift;
}
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary pb-28 pt-6 sm:pt-10">
    <div v-if="status === 'pending' && !about" class="flex flex-1 items-center justify-center py-20">
      <div class="h-10 w-10 animate-spin rounded-full border-4 border-box-300 border-t-accent-500"></div>
    </div>

    <div v-else-if="about" class="mx-auto w-full max-w-4xl px-4 sm:px-6 lg:px-8">
      <!-- Hero -->
      <section class="text-center">
        <span class="inline-block rounded-full bg-accent-100 dark:bg-accent-950 px-4 py-1.5 text-xs font-semibold text-accent-500">
          {{ about.badge }}
        </span>
        <h1 class="mt-4 text-2xl sm:text-4xl font-extrabold text-primary-700">
          {{ about.title }}
        </h1>
        <p class="mx-auto mt-3 max-w-2xl text-sm sm:text-base leading-7 text-primary-400">
          {{ about.subtitle }}
        </p>
      </section>

      <!-- Features Grid -->
      <section class="mt-12 sm:mt-16">
        <h2 class="text-center text-lg sm:text-xl font-bold text-primary-700">
          چرا چیکادو؟
        </h2>

        <div class="mt-6 grid grid-cols-1 gap-4 sm:grid-cols-2 sm:gap-6">
          <div
            v-for="f in about.features"
            :key="f.id"
            class="flex items-start gap-4 rounded-3xl border border-box-300 bg-box-primary p-5 sm:p-6 shadow-sm transition hover:shadow-md"
          >
            <div class="flex h-12 w-12 flex-shrink-0 items-center justify-center rounded-2xl bg-accent-100 text-accent-500 dark:bg-accent-950">
              <component :is="getIcon(f.iconName)" class="h-6 w-6" />
            </div>

            <div>
              <h3 class="text-base font-bold text-primary-700">{{ f.title }}</h3>
              <p class="mt-1 text-xs sm:text-sm leading-6 text-primary-400">{{ f.desc }}</p>
            </div>
          </div>
        </div>
      </section>

      <!-- Vision & Creator Card -->
      <section class="mt-12 sm:mt-16 rounded-3xl border border-box-300 bg-box-primary p-6 sm:p-8 text-center shadow-sm">
        <h2 class="text-lg sm:text-xl font-bold text-primary-700">
          {{ about.visionTitle }}
        </h2>
        <p class="mx-auto mt-2 max-w-xl text-xs sm:text-sm leading-6 text-primary-400">
          {{ about.visionDesc }}
        </p>

        <div class="mt-6 flex flex-wrap items-center justify-center gap-3">
          <NuxtLink
            to="/"
            class="rounded-full bg-accent-500 px-6 py-2.5 text-sm font-semibold text-white transition hover:bg-accent-600 active:scale-95 shadow-sm"
          >
            مشاهده پروفایل من
          </NuxtLink>
          <NuxtLink
            to="/calendar"
            class="rounded-full border border-box-300 bg-box-secondary px-6 py-2.5 text-sm font-medium text-primary-500 transition hover:bg-box-tertiary active:scale-95"
          >
            تقویم مناسبت‌ها
          </NuxtLink>
        </div>
      </section>
    </div>

    <BottomNav />
  </div>
</template>
