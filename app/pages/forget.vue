<script lang="ts" setup>
import { ref } from 'vue';
import type { AuthResponse } from '~~/shared/types';

const username = ref('');
const isLoading = ref(false);
const message = ref('');
const errorMessage = ref('');

const notify = useNotify();

async function handleSubmit() {
  if (!username.value || isLoading.value) return;

  isLoading.value = true;
  message.value = '';
  errorMessage.value = '';

  try {
    const res = await $fetch<AuthResponse>('/api/auth/forget-password', {
      method: 'POST',
      body: {
        username: username.value,
      },
    });

    if (res.success) {
      message.value = res.message;
      notify.success(res.message);
    }
  } catch {
    errorMessage.value = 'خطایی در ارسال کد رخ داد. لطفاً دوباره تلاش کنید.';
    notify.error('خطا در ارسال کد');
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
          فراموشی گذرواژه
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
            شماره تلفن یا ایمیل خود را وارد کنید
          </label>

          <input
            id="username"
            v-model="username"
            name="username"
            type="text"
            autocomplete="username"
            placeholder="شماره تلفن یا ایمیل خود را وارد کنید"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <p v-if="message" class="text-xs text-green-600 text-center">
          {{ message }}
        </p>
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
            ارسال کد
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

            در حال ارسال...
          </span>
        </button>
      </form>

      <!-- Back to login -->
      <p class="text-center text-sm text-primary-400">
        رمز عبور را به یاد آوردید؟

        <NuxtLink
          to="/login"
          class="font-semibold text-accent-500 hover:underline"
        >
          ورود به حساب
        </NuxtLink>
      </p>
    </div>
  </div>
</template>
