<script lang="ts" setup>
import { computed, nextTick, onMounted, ref } from 'vue';
import { OTP_RESEND_COOLDOWN_SECONDS, useOtpCooldown } from '~/composables/useOtpCooldown';
import {
  buildAuthRoute,
  isProfileInviteRedirect,
  resolvePostAuthRedirect,
} from '~/utils/authRedirect';
import {
  analyzeLoginIdentifier,
  createSanitizedInputHandlers,
  sanitizeIranPhoneInput,
  sanitizeLoginIdentifierInput,
} from '~/utils/username';

const mode = ref<'password' | 'otp'>('password');
const identifier = ref('');
const password = ref('');
const phoneNumber = ref('');
const otpCode = ref('');
const otpSent = ref(false);
const isLoading = ref(false);
const resendingOtp = ref(false);
const errorMessage = ref('');
const identifierSubmitted = ref(false);
const otpPhoneInput = ref<HTMLInputElement | null>(null);

const route = useRoute();
const notify = useNotify();
const auth = useAuth();
const postAuthRedirect = computed(() => resolvePostAuthRedirect(route.query.redirect));
const registerLink = computed(() => buildAuthRoute('/register', route.query.redirect));
const forgetLink = computed(() => buildAuthRoute('/forget', route.query.redirect));
const isInviteRedirect = computed(() => isProfileInviteRedirect(route.query.redirect));
const {
  remainingSeconds: otpCooldownSeconds,
  start: startOtpCooldown,
  reset: resetOtpCooldown,
} = useOtpCooldown(OTP_RESEND_COOLDOWN_SECONDS);

onMounted(async () => {
  if (!auth.isAuthenticated.value && auth.hasSessionHint()) {
    const recovered = await auth.refreshSession();
    if (recovered) {
      await navigateTo(postAuthRedirect.value, { replace: true });
    }
  }
});

const identifierInfo = computed(() => analyzeLoginIdentifier(identifier.value));
const identifierError = computed(() =>
  identifierSubmitted.value
    ? identifierInfo.value.submitError
    : identifierInfo.value.liveError
);

const clearErrorMessage = () => {
  errorMessage.value = '';
};

const { onInput: handleIdentifierInput, onPaste: handleIdentifierPaste } =
  createSanitizedInputHandlers(identifier, sanitizeLoginIdentifierInput, clearErrorMessage);

const { onInput: handleOtpPhoneInput, onPaste: handleOtpPhonePaste } =
  createSanitizedInputHandlers(phoneNumber, sanitizeIranPhoneInput, clearErrorMessage);

async function handlePasswordLogin() {
  identifierSubmitted.value = true;
  if (identifierInfo.value.submitError || !password.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.loginWithPassword({
      identifier: identifierInfo.value.normalized,
      password: password.value,
    });

    if (res.success) {
      notify.success('خوش آمدید!');
      await navigateTo(postAuthRedirect.value, { replace: true });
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
    otpCode.value = '';
    otpSent.value = true;
    startOtpCooldown();
    notify.success('کد یک‌بارمصرف ارسال شد');
  } catch (err: unknown) {
    const fetchErr = err as {
      statusCode?: number;
      status?: number;
      response?: { status?: number };
      data?: { message?: string };
    };
    const status = fetchErr?.statusCode ?? fetchErr?.status ?? fetchErr?.response?.status;
    if (status === 404) {
      await navigateTo(
        buildAuthRoute('/register', route.query.redirect, {
          phone: phoneNumber.value,
          reason: 'not_registered',
        })
      );
      return;
    }
    errorMessage.value = fetchErr?.data?.message || 'خطا در ارسال کد یک‌بارمصرف';
    notify.error('ارسال کد ناموفق بود');
  } finally {
    isLoading.value = false;
  }
}

async function handleResendOtp() {
  if (!phoneNumber.value || resendingOtp.value || otpCooldownSeconds.value > 0) return;

  resendingOtp.value = true;
  errorMessage.value = '';

  try {
    await auth.sendOtp(phoneNumber.value, 1);
    otpCode.value = '';
    startOtpCooldown();
    notify.success('کد یک‌بارمصرف جدید ارسال شد');
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'خطا در ارسال مجدد کد یک‌بارمصرف';
    notify.error('ارسال مجدد کد ناموفق بود');
  } finally {
    resendingOtp.value = false;
  }
}

async function handleEditOtpPhone() {
  otpSent.value = false;
  otpCode.value = '';
  errorMessage.value = '';
  resetOtpCooldown();
  await nextTick();
  otpPhoneInput.value?.focus();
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
      await navigateTo(postAuthRedirect.value, { replace: true });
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
      <div class="flex flex-col items-center text-center">
        <BrandLogo variant="stacked" />
      </div>

      <div
        v-if="isInviteRedirect"
        role="status"
        class="rounded-2xl border border-accent-300/60 bg-accent-100/80 px-4 py-3 text-center text-xs font-medium leading-6 text-accent-700 dark:border-accent-400/40 dark:bg-accent-950/60"
      >
        برای مشاهده پروفایل دوستت وارد شو.
        <br />
        اگر هنوز حساب نداری،
        <NuxtLink :to="registerLink" class="font-bold underline">
          ثبت‌نام کن
        </NuxtLink>
        تا بعد از تایید مستقیم به پروفایلش هدایت شوی.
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
            {{ identifierInfo.label }}
          </label>
          <input
            id="identifier"
            :value="identifier"
            name="identifier"
            type="text"
            inputmode="text"
            :dir="identifier ? 'ltr' : 'rtl'"
            :maxlength="identifierInfo.mode === 'phone' ? 11 : undefined"
            autocapitalize="none"
            autocorrect="off"
            spellcheck="false"
            autocomplete="username"
            required
            class="w-full rounded-xl border bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:ring-1"
            :class="[
              identifier ? 'text-left' : 'text-right',
              identifierError
                ? 'border-red-500 focus:border-red-500 focus:ring-red-500'
                : 'border-box-300 focus:border-accent-500 focus:ring-accent-500',
            ]"
            @input="handleIdentifierInput"
            @paste="handleIdentifierPaste"
          />
          <p v-if="identifierError" class="text-[11px] leading-4 text-red-500">
            {{ identifierError }}
          </p>
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="password" class="text-sm font-medium text-primary-400">
            گذرواژه
          </label>
          <PasswordInput
            id="password"
            v-model="password"
            name="password"
            autocomplete="current-password"
            required
          />
        </div>

        <p v-if="errorMessage" class="text-xs text-red-500 text-center">
          {{ errorMessage }}
        </p>

        <div class="text-left">
          <NuxtLink :to="forgetLink" class="text-xs text-accent-500 hover:underline">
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
        <template v-if="!otpSent">
          <div class="flex flex-col gap-1.5">
            <label for="phoneNumber" class="text-sm font-medium text-primary-400">
              شماره موبایل
            </label>
            <input
              id="phoneNumber"
              ref="otpPhoneInput"
              :value="phoneNumber"
              name="phoneNumber"
              type="tel"
              inputmode="numeric"
              dir="ltr"
              maxlength="11"
              autocomplete="tel"
              required
              class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
              @input="handleOtpPhoneInput"
              @paste="handleOtpPhonePaste"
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
            {{ isLoading ? 'در حال ارسال...' : 'ارسال کد یک‌بارمصرف' }}
          </button>
        </template>

        <OtpVerifySection
          v-else
          v-model="otpCode"
          :phone-number="phoneNumber"
          :cooldown-seconds="otpCooldownSeconds"
          :loading="isLoading"
          :resending="resendingOtp"
          :error-message="errorMessage"
          code-label="کد یک‌بارمصرف"
          @confirm-edit-phone="handleEditOtpPhone"
          @resend="handleResendOtp"
        />
      </form>

      <div class="flex items-center gap-3">
        <hr class="flex-1 border-box-300" />
        <span class="text-xs text-primary-350">یا</span>
        <hr class="flex-1 border-box-300" />
      </div>

      <p class="text-center text-sm text-primary-400">
        حساب کاربری ندارید؟
        <NuxtLink :to="registerLink" class="font-semibold text-accent-500 hover:underline">
          ثبت‌نام کنید
        </NuxtLink>
      </p>

      <div class="text-center">
        <NuxtLink
          to="/about"
          class="inline-flex items-center gap-1 text-xs font-medium text-primary-400 transition hover:text-accent-500"
        >
          <span>آشنایی با چیکادو و دانلود اپلیکیشن</span>
        </NuxtLink>
      </div>
    </div>
  </div>
</template>
