<script lang="ts" setup>
import IconChevronRight from '~icons/mdi/chevron-right';
import { formatIsoToJFull } from '~/utils/jalali';
import type { ReservedItem } from '~~/shared/types';

const goBack = useGoBack('/');

const { data: reserved, status, error, refresh } = await useApiFetch<ReservedItem[]>(
  '/api/v1/profile/reserved'
);
</script>

<template>
  <div class="flex min-h-screen flex-col bg-background-secondary">
    <div class="mx-auto w-full max-w-5xl px-4 sm:px-6 lg:px-8 pb-32 pt-6">
      <div class="flex items-center justify-between">
        <button
          type="button"
          class="flex h-10 w-10 items-center justify-center rounded-full bg-box-secondary text-primary-500 transition active:scale-90 hover:bg-box-tertiary"
          aria-label="بازگشت"
          @click="goBack"
        >
          <IconChevronRight class="h-5 w-5" />
        </button>

        <h1 class="text-base sm:text-lg font-bold text-primary-700">
          رزرو شده توسط من
        </h1>

        <div class="w-10"></div>
      </div>

      <div class="mt-4 text-center">
        <p class="text-xs sm:text-sm text-primary-400">
          کادوهایی که برای دوستانت رزرو کرده‌ای
        </p>
      </div>

      <div v-if="status === 'pending' && !reserved" class="mt-16 flex justify-center">
        <div class="h-10 w-10 animate-spin rounded-full border-4 border-box-300 border-t-accent-500"></div>
      </div>

      <div v-else-if="error" class="mt-16 text-center">
        <p class="text-sm text-red-500">خطا در دریافت لیست رزروها</p>
        <button
          type="button"
          class="mt-3 rounded-full bg-accent-500 px-4 py-2 text-xs text-white"
          @click="() => refresh()"
        >
          تلاش دوباره
        </button>
      </div>

      <div
        v-else-if="reserved && reserved.length"
        class="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-4 md:grid-cols-4 lg:grid-cols-4"
      >
        <NuxtLink
          v-for="r in reserved"
          :key="r.id"
          :to="r.ownerId ? `/users/${r.ownerId}/wishlist/${r.id}` : '/profile'"
          class="group flex flex-col rounded-3xl border border-box-300 bg-box-primary p-3 shadow-sm transition hover:shadow-md active:scale-[0.98]"
        >
          <div class="relative aspect-square w-full overflow-hidden rounded-2xl bg-box-secondary">
            <img
              :src="r.image"
              :alt="r.alt"
              class="h-full w-full object-cover transition duration-300 group-hover:scale-105"
            />
            <img
              :src="r.reserverAvatar"
              alt=""
              class="absolute right-1.5 top-1.5 h-8 w-8 rounded-full border-2 border-box-primary object-cover shadow"
            />
          </div>

          <div class="mt-3 flex flex-1 flex-col justify-between">
            <div>
              <h2 class="truncate text-sm font-semibold text-primary-700 transition group-hover:text-accent-500">{{ r.title }}</h2>
              <p v-if="r.ownerName" class="mt-0.5 truncate text-[11px] text-primary-400">
                برای {{ r.ownerName }}
              </p>
            </div>
            <div class="mt-2 flex flex-wrap items-center justify-between gap-1">
              <span class="rounded-full bg-box-secondary px-2.5 py-0.5 text-[11px] font-medium text-accent-500">
                {{ r.status }}
              </span>
              <span
                v-if="r.targetDate"
                class="rounded-full bg-box-secondary px-2 py-0.5 text-[10px] font-medium text-primary-500"
              >
                {{ formatIsoToJFull(r.targetDate) }}
              </span>
            </div>
          </div>
        </NuxtLink>
      </div>

      <div
        v-else
        class="mt-16 rounded-3xl bg-box-primary p-12 text-center shadow-sm"
      >
        <span class="text-4xl">🎁</span>
        <p class="mt-3 text-sm font-medium text-primary-500">
          هنوز کادویی را رزرو نکرده‌اید.
        </p>
        <p class="mt-1 text-xs text-primary-350">
          به لیست کادو دوستانت سر بزن و کادوی موردنظرت را رزرو کن.
        </p>
      </div>
    </div>

    <BottomNav />
  </div>
</template>
