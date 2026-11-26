<script lang="ts" setup>
import { ref } from 'vue';

const mode = ref<'password' | 'otp'>('password');
const identifier = ref('');
const password = ref('');
const phoneNumber = ref('');
const otpCode = ref('');
const otpSent = ref(false);
const isLoading = ref(false);
const errorMessage = ref('');

const notify = useNotify();
const auth = useAuth();

async function handlePasswordLogin() {
  if (!identifier.value || !password.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.loginWithPassword({
      identifier: identifier.value,
      password: password.value,
    });

    if (res.success) {
      notify.success('خوش آمدید!');
      await navigateTo('/', { replace: true });
    }
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'نام کاربری/موبایل یا گذرواژه اشتباه است';
    notify.error('ورود ناموفق بود');
  } finally {
    isLoading.value = false;
  }
}

async function handleSendOtp() {
  if (!phoneNumber.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    await auth.sendOtp(phoneNumber.value, 1);
    otpSent.value = true;
    notify.success('کد یک‌بارمصرف ارسال شد');
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'خطا در ارسال کد یک‌بارمصرف';
    notify.error('ارسال کد ناموفق بود');
  } finally {
    isLoading.value = false;
  }
}

async function handleOtpLogin() {
  if (!phoneNumber.value || !otpCode.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.loginWithOtp({
      phoneNumber: phoneNumber.value,
      code: otpCode.value,
    });

    if (res.success) {
      notify.success('خوش آمدید!');
      await navigateTo('/', { replace: true });
    }
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'کد یک‌بارمصرف نامعتبر یا منقضی است';
    notify.error('ورود ناموفق بود');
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
      <div class="flex flex-col gap-1 text-center">
        <span class="text-3xl font-extrabold tracking-tight text-accent-500">
          ✦ Chikado
        </span>
        <p class="text-sm text-primary-350">خوش آمدید! لطفاً وارد شوید</p>
      </div>

      <!-- Login Mode Switcher -->
      <div class="grid grid-cols-2 gap-2 rounded-2xl bg-box-secondary p-1">
        <button
          type="button"
          class="rounded-xl py-2 text-xs font-semibold transition"
          :class="mode === 'password' ? 'bg-accent-500 text-white shadow-sm' : 'text-primary-400'"
          @click="mode = 'password'; errorMessage = ''"
        >
          ورود با رمز عبور
        </button>
        <button
          type="button"
          class="rounded-xl py-2 text-xs font-semibold transition"
          :class="mode === 'otp' ? 'bg-accent-500 text-white shadow-sm' : 'text-primary-400'"
          @click="mode = 'otp'; errorMessage = ''"
        >
          ورود با کد یک‌بارمصرف
        </button>
      </div>

      <!-- Password Login Form -->
      <form
        v-if="mode === 'password'"
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="handlePasswordLogin"
      >
        <div class="flex flex-col gap-1.5">
          <label for="identifier" class="text-sm font-medium text-primary-400">
            نام کاربری یا شماره موبایل
          </label>
          <input
            id="identifier"
            v-model="identifier"
            name="identifier"
            type="text"
            autocomplete="username"
            placeholder="نام کاربری یا 09123456789"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="password" class="text-sm font-medium text-primary-400">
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

        <p v-if="errorMessage" class="text-xs text-red-500 text-center">
          {{ errorMessage }}
        </p>

        <div class="text-left">
          <NuxtLink to="/forget" class="text-xs text-accent-500 hover:underline">
            گذرواژه را فراموش کرده‌اید؟
          </NuxtLink>
        </div>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          {{ isLoading ? 'در حال ورود...' : 'ورود' }}
        </button>
      </form>

      <!-- OTP Login Form -->
      <form
        v-else
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="otpSent ? handleOtpLogin() : handleSendOtp()"
      >
        <div class="flex flex-col gap-1.5">
          <label for="phoneNumber" class="text-sm font-medium text-primary-400">
            شماره موبایل
          </label>
          <input
            id="phoneNumber"
            v-model="phoneNumber"
            name="phoneNumber"
            type="tel"
            dir="ltr"
            autocomplete="tel"
            placeholder="09123456789"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <div v-if="otpSent" class="flex flex-col gap-1.5">
          <label for="otpCode" class="text-sm font-medium text-primary-400">
            کد یک‌بارمصرف
          </label>
          <input
            id="otpCode"
            v-model="otpCode"
            name="otpCode"
            type="text"
            inputmode="numeric"
            dir="ltr"
            maxlength="6"
            placeholder="123456"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-center text-base tracking-widest text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <p v-if="errorMessage" class="text-xs text-red-500 text-center">
          {{ errorMessage }}
        </p>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          {{ otpSent ? (isLoading ? 'در حال بررسی...' : 'تایید و ورود') : (isLoading ? 'در حال ارسال...' : 'ارسال کد یک‌بارمصرف') }}
        </button>
      </form>

      <div class="flex items-center gap-3">
        <hr class="flex-1 border-box-300" />
        <span class="text-xs text-primary-350">یا</span>
        <hr class="flex-1 border-box-300" />
      </div>

      <p class="text-center text-sm text-primary-400">
        حساب کاربری ندارید؟
        <NuxtLink to="/register" class="font-semibold text-accent-500 hover:underline">
          ثبت‌نام کنید
        </NuxtLink>
      </p>
    </div>
  </div>
</template>
