<script lang="ts" setup>
import type { ProfileResponse } from '~~/shared/types';

const config = useRuntimeConfig();
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
const { data: profile, status, error, refresh } = await useFetch<ProfileResponse>(
  `${config.public.apiBase}/api/v1/profile`,
  {
    credentials: 'include',
    headers,
  }
);

function handleEditProfile() {
  navigateTo('/profile/edit');
}
</script>

<template>
  <div v-if="status === 'pending' && !profile" class="flex min-h-screen items-center justify-center bg-background-secondary">
    <div class="flex flex-col items-center gap-3">
      <div class="h-10 w-10 animate-spin rounded-full border-4 border-box-300 border-t-accent-500"></div>
      <p class="text-xs text-primary-400">در حال بارگذاری پروفایل...</p>
    </div>
  </div>

  <div v-else-if="error" class="flex min-h-screen flex-col items-center justify-center bg-background-secondary p-6 text-center">
    <div class="rounded-3xl border border-box-300 bg-box-primary p-8 shadow-sm max-w-sm w-full">
      <p class="text-sm font-semibold text-red-500">خطا در دریافت اطلاعات پروفایل</p>
      <p class="mt-2 text-xs text-primary-350">{{ error.statusMessage || error.message }}</p>
      <button
        type="button"
        class="mt-5 rounded-full bg-accent-500 px-5 py-2 text-xs font-semibold text-white transition active:scale-95"
        @click="() => refresh()"
      >
        تلاش مجدد
      </button>
    </div>
  </div>

  <ProfileView
    v-else-if="profile"
    is-owner
    :user="profile.user"
    :wishlist="profile.wishlist"
    :wishlist-count="profile.wishlistCount"
    :reserved="profile.reserved"
    :reserved-count="profile.reservedCount"
    @edit="handleEditProfile"
  />
</template>
