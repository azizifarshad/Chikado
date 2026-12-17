<script lang="ts" setup>
import { computed, ref, watch } from 'vue';
import type { UserGender } from '~~/shared/types';
import { OTP_RESEND_COOLDOWN_SECONDS, useOtpCooldown } from '~/composables/useOtpCooldown';
import {
  buildAuthRoute,
  isProfileInviteRedirect,
  resolvePostAuthRedirect,
} from '~/utils/authRedirect';
import { MIN_PASSWORD_LENGTH, validatePassword } from '~/utils/password';
import {
  createSanitizedInputHandlers,
  normalizeUsername,
  sanitizeIranPhoneInput,
  validateInstagramUsername,
} from '~/utils/username';

const route = useRoute();

const isNotRegisteredRedirect = computed(() => route.query.reason === 'not_registered');
const postAuthRedirect = computed(() => resolvePostAuthRedirect(route.query.redirect));
const loginLink = computed(() => buildAuthRoute('/login', route.query.redirect));
const isInviteRedirect = computed(() => isProfileInviteRedirect(route.query.redirect));

const name = ref('');
const username = ref('');
const phoneNumber = ref(
  typeof route.query.phone === 'string' ? sanitizeIranPhoneInput(route.query.phone) : ''
);
const birthDate = ref('');
const gender = ref<UserGender | ''>('');
const password = ref('');
const confirmPassword = ref('');
const otpCode = ref('');
const step = ref<'register' | 'verify-otp'>('register');
const isLoading = ref(false);
const resendingOtp = ref(false);
const errorMessage = ref('');
const submitAttempted = ref(false);

const notify = useNotify();
const auth = useAuth();
const {
  remainingSeconds: otpCooldownSeconds,
  start: startOtpCooldown,
  reset: resetOtpCooldown,
} = useOtpCooldown(OTP_RESEND_COOLDOWN_SECONDS);

watch(
  [name, username, phoneNumber, birthDate, gender, password, confirmPassword],
  () => {
    if (errorMessage.value) errorMessage.value = '';
  }
);

async function handleSubmit() {
  submitAttempted.value = true;
  if (
    !name.value.trim() ||
    !username.value ||
    !phoneNumber.value ||
    !birthDate.value ||
    !gender.value ||
    !password.value ||
    !confirmPassword.value ||
    isLoading.value
  ) {
    errorMessage.value = 'لطفاً تمام فیلدهای اجباری را تکمیل کنید.';
    return;
  }

  const usernameErr = validateInstagramUsername(username.value);
  if (usernameErr) {
    errorMessage.value = usernameErr;
    return;
  }

  const passwordErr = validatePassword(password.value);
  if (passwordErr) {
    errorMessage.value = passwordErr;
    return;
  }

  if (password.value !== confirmPassword.value) {
    errorMessage.value = 'گذرواژه‌ها مطابقت ندارند!';
    notify.error('گذرواژه‌ها مطابقت ندارند!');
    return;
  }

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.register({
      name: name.value.trim(),
      username: normalizeUsername(username.value),
      phoneNumber: phoneNumber.value,
      birthDate: birthDate.value,
      gender: gender.value,
      password: password.value,
    });

    if (res.success) {
      notify.success('کد تایید به شماره موبایل شما ارسال شد');
      otpCode.value = '';
      step.value = 'verify-otp';
      startOtpCooldown();
    }
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value =
      fetchErr?.data?.message || 'خطایی در ثبت‌نام رخ داد. لطفاً مجدداً تلاش کنید.';
    notify.error('ثبت‌نام انجام نشد');
  } finally {
    isLoading.value = false;
  }
}

async function handleVerifyOtp() {
  if (!otpCode.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.verifyOtp({
      phoneNumber: phoneNumber.value,
      code: otpCode.value,
    });

    if (res.success) {
      notify.success('حساب شما با موفقیت تایید شد');
      await navigateTo(postAuthRedirect.value, { replace: true });
    }
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'کد تایید نامعتبر یا منقضی است';
    notify.error('تایید کد انجام نشد');
  } finally {
    isLoading.value = false;
  }
}

async function handleResendOtp() {
  if (!phoneNumber.value || resendingOtp.value || otpCooldownSeconds.value > 0) return;

  resendingOtp.value = true;
  errorMessage.value = '';

  try {
    await auth.sendOtp(phoneNumber.value, 0);
    otpCode.value = '';
    startOtpCooldown();
    notify.success('کد تایید جدید ارسال شد');
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'خطا در ارسال مجدد کد تایید';
    notify.error('ارسال مجدد کد ناموفق بود');
  } finally {
    resendingOtp.value = false;
  }
}

function handleEditPhone() {
  step.value = 'register';
  otpCode.value = '';
  errorMessage.value = '';
  resetOtpCooldown();
}

const { onInput: handlePhoneInput, onPaste: handlePhonePaste } =
  createSanitizedInputHandlers(phoneNumber, sanitizeIranPhoneInput);
</script>

<template>
  <div
    class="flex flex-1 items-center justify-center bg-background-secondary px-4 py-8 sm:py-12"
  >
    <div
      class="flex w-full max-w-sm sm:max-w-md flex-col gap-6 rounded-3xl border border-box-300 bg-box-primary p-6 sm:p-8 shadow-xl transition-colors duration-300"
    >
      <div class="flex flex-col items-center gap-1 text-center">
        <BrandLogo variant="stacked" />
        <p class="text-sm text-primary-350">
          {{ step === 'register' ? 'ثبت نام' : 'تایید شماره موبایل' }}
        </p>
      </div>

      <div
        v-if="step === 'register' && isNotRegisteredRedirect"
        role="status"
        class="rounded-2xl border border-accent-300/60 bg-accent-100/80 px-4 py-3 text-center text-xs font-medium leading-6 text-accent-700 dark:border-accent-400/40 dark:bg-accent-950/60"
      >
        حساب تاییدشده‌ای با این شماره یافت نشد.
        <br />
        اگر ثبت نام نکردید حالا ثبت نام کنید.
      </div>

      <div
        v-else-if="step === 'register' && isInviteRedirect"
        role="status"
        class="rounded-2xl border border-accent-300/60 bg-accent-100/80 px-4 py-3 text-center text-xs font-medium leading-6 text-accent-700 dark:border-accent-400/40 dark:bg-accent-950/60"
      >
        پس از ثبت‌نام و تایید شماره موبایل، مستقیم به پروفایل دوستت هدایت می‌شوی.
      </div>

      <form
        v-if="step === 'register'"
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="handleSubmit"
      >
        <div class="flex flex-col gap-1.5">
          <label for="name" class="text-sm font-medium text-primary-400">
            نام نمایشی
          </label>
          <input
            id="name"
            v-model="name"
            name="name"
            type="text"
            autocomplete="name"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="username" class="text-sm font-medium text-primary-400">
            نام کاربری
          </label>
          <UsernameInput
            id="username"
            v-model="username"
            placeholder="با حروف انگلیسی"
            :force-validate="submitAttempted"
            required
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="phoneNumber" class="text-sm font-medium text-primary-400">
            شماره موبایل
          </label>
          <input
            id="phoneNumber"
            :value="phoneNumber"
            name="phoneNumber"
            type="tel"
            inputmode="numeric"
            dir="ltr"
            maxlength="11"
            autocomplete="tel"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
            @input="handlePhoneInput"
            @paste="handlePhonePaste"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="birthDate" class="text-sm font-medium text-primary-400">
            تاریخ تولد
          </label>
          <JalaliDateField
            id="birthDate"
            v-model="birthDate"
            placeholder="انتخاب تاریخ تولد"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="gender" class="text-sm font-medium text-primary-400">
            جنسیت
          </label>
          <GenderSelector id="gender" v-model="gender" />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="password" class="text-sm font-medium text-primary-400">
            گذرواژه
          </label>
          <PasswordInput
            id="password"
            v-model="password"
            name="password"
            autocomplete="new-password"
            :min-length="MIN_PASSWORD_LENGTH"
            :force-validate="submitAttempted"
            required
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="confirmPassword" class="text-sm font-medium text-primary-400">
            تایید گذرواژه
          </label>
          <PasswordInput
            id="confirmPassword"
            v-model="confirmPassword"
            name="confirmPassword"
            autocomplete="new-password"
            required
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
          {{ isLoading ? 'در حال ثبت نام...' : 'ثبت نام و ارسال کد تایید' }}
        </button>
      </form>

      <form
        v-else
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="handleVerifyOtp"
      >
        <OtpVerifySection
          v-model="otpCode"
          :phone-number="phoneNumber"
          :cooldown-seconds="otpCooldownSeconds"
          :loading="isLoading"
          :resending="resendingOtp"
          :error-message="errorMessage"
          subtitle="کد ۶ رقمی ارسال‌شده به شماره زیر را وارد کنید"
          @confirm-edit-phone="handleEditPhone"
          @resend="handleResendOtp"
        />
      </form>

      <div class="flex items-center gap-3">
        <hr class="flex-1 border-box-300" />
        <span class="text-xs text-primary-350">یا</span>
        <hr class="flex-1 border-box-300" />
      </div>

      <p class="text-center text-sm text-primary-400">
        حساب کاربری دارید؟
        <NuxtLink :to="loginLink" class="font-semibold text-accent-500 hover:underline">
          ورود
        </NuxtLink>
      </p>
    </div>
  </div>
</template>
