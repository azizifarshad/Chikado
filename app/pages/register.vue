<script lang="ts" setup>
import { ref } from 'vue';
import type { AuthResponse } from '~~/shared/types';

const username = ref('');
const password = ref('');
const confirmPassword = ref('');
const isLoading = ref(false);
const errorMessage = ref('');

const notify = useNotify();

async function handleSubmit() {
  if (
    !username.value ||
    !password.value ||
    !confirmPassword.value ||
    isLoading.value
  ) {
    return;
  }

  if (password.value !== confirmPassword.value) {
    notify.error('گذرواژه‌ها مطابقت ندارند!');
    return;
  }

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await $fetch<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: {
        username: username.value,
        password: password.value,
        confirmPassword: confirmPassword.value,
      },
    });

    if (res.success) {
      notify.success(res.message);
      await navigateTo('/', { replace: true });
    }
  } catch {
    errorMessage.value = 'خطایی در ثبت‌نام رخ داد. لطفاً مجدداً تلاش کنید.';
    notify.error('ثبت‌نام انجام نشد');
  } finally {
    isLoading.value = false;
  }
}
</script>

<template>
  <div
    class="flex flex-1 items-center justify-center bg-background-secondary px-4 py-8 sm:py-12"
  >
    <div
      class="flex w-full max-w-sm sm:max-w-md flex-col gap-6 rounded-3xl border border-box-300 bg-box-primary p-6 sm:p-8 shadow-xl transition-colors duration-300"
    >
      <!-- Logo / Title -->
      <div class="flex flex-col gap-1 text-center">
        <span
          class="text-3xl font-extrabold tracking-tight text-accent-500"
        >
          ✦ Chikado
        </span>

        <p class="text-sm text-primary-350">
          ثبت نام
        </p>
      </div>

      <!-- Form -->
      <form
        @submit.prevent="handleSubmit"
        class="flex flex-col gap-4"
        novalidate
      >
        <!-- Username -->
        <div class="flex flex-col gap-1.5">
          <label
            for="username"
            class="text-sm font-medium text-primary-400"
          >
            نام کاربری
          </label>

          <input
            id="username"
            v-model="username"
            name="username"
            type="text"
            autocomplete="username"
            placeholder="نام کاربری خود را وارد کنید"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <!-- Password -->
        <div class="flex flex-col gap-1.5">
          <label
            for="password"
            class="text-sm font-medium text-primary-400"
          >
            گذرواژه
          </label>

          <input
            id="password"
            v-model="password"
            name="password"
            type="password"
            autocomplete="current-password"
            placeholder="گذرواژه خود را وارد کنید"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <!-- Confirm Password -->
        <div class="flex flex-col gap-1.5">
          <label
            for="confirmPassword"
            class="text-sm font-medium text-primary-400"
          >
            تایید گذرواژه
          </label>

          <input
            id="confirmPassword"
            v-model="confirmPassword"
            name="confirmPassword"
            type="password"
            autocomplete="current-password"
            placeholder="تایید گذرواژه خود را وارد کنید"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <p v-if="errorMessage" class="text-xs text-red-500 text-center">
          {{ errorMessage }}
        </p>

        <!-- Submit -->
        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 hover:opacity-95 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          <span v-if="!isLoading">
            ثبت نام
          </span>

          <span
            v-else
            class="flex items-center justify-center gap-2"
          >
            <svg
              class="h-4 w-4 animate-spin"
              fill="none"
              viewBox="0 0 24 24"
            >
              <circle
                class="opacity-25"
                cx="12"
                cy="12"
                r="10"
                stroke="currentColor"
                stroke-width="4"
              />

              <path
                class="opacity-75"
                fill="currentColor"
                d="M4 12a8 8 0 018-8v8z"
              />
            </svg>

            در حال ثبت نام...
          </span>
        </button>
      </form>

      <!-- Divider -->
      <div class="flex items-center gap-3">
        <hr class="flex-1 border-box-300" />

        <span class="text-xs text-primary-350">
          یا
        </span>

        <hr class="flex-1 border-box-300" />
      </div>

      <!-- Login link -->
      <p class="text-center text-sm text-primary-400">
        حساب کاربری دارید؟

        <NuxtLink
          to="/login"
          class="font-semibold text-accent-500 hover:underline"
        >
          ورود
        </NuxtLink>
      </p>
    </div>
  </div>
</template>
