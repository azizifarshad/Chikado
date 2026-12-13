<script lang="ts" setup>
import { ref, watch } from 'vue';
import { buildAuthRoute } from '~/utils/authRedirect';
import { MIN_PASSWORD_LENGTH, validatePassword } from '~/utils/password';
import { createSanitizedInputHandlers, sanitizeIranPhoneInput } from '~/utils/username';

const phoneNumber = ref('');
const code = ref('');
const newPassword = ref('');
const step = ref<'send' | 'reset'>('send');
const isLoading = ref(false);
const resetSubmitted = ref(false);
const message = ref('');
const errorMessage = ref('');

const route = useRoute();
const notify = useNotify();
const auth = useAuth();
const loginLink = computed(() => buildAuthRoute('/login', route.query.redirect));

watch([phoneNumber, code, newPassword], () => {
  if (errorMessage.value) errorMessage.value = '';
});

const { onInput: handlePhoneInput, onPaste: handlePhonePaste } =
  createSanitizedInputHandlers(phoneNumber, sanitizeIranPhoneInput);

async function handleSendCode() {
  if (!phoneNumber.value || isLoading.value) return;

  isLoading.value = true;
  message.value = '';
  errorMessage.value = '';

  try {
    await auth.sendOtp(phoneNumber.value, 2);
    message.value = 'کد بازیابی به شماره موبایل شما ارسال شد';
    notify.success(message.value);
    resetSubmitted.value = false;
    step.value = 'reset';
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'خطایی در ارسال کد رخ داد. لطفاً دوباره تلاش کنید.';
    notify.error('خطا در ارسال کد');
  } finally {
    isLoading.value = false;
  }
}

async function handleResetPassword() {
  resetSubmitted.value = true;
  if (isLoading.value) return;

  if (!phoneNumber.value || !code.value || !newPassword.value) {
    errorMessage.value = 'لطفاً کد تایید و گذرواژه جدید را وارد کنید.';
    return;
  }

  const passwordErr = validatePassword(newPassword.value);
  if (passwordErr) {
    errorMessage.value = passwordErr;
    return;
  }

  isLoading.value = true;
  message.value = '';
  errorMessage.value = '';

  try {
    await auth.resetPassword({
      phoneNumber: phoneNumber.value,
      code: code.value,
      newPassword: newPassword.value,
    });
    notify.success('گذرواژه با موفقیت تغییر یافت');
    await navigateTo(loginLink.value, { replace: true });
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'خطایی در تغییر گذرواژه رخ داد.';
    notify.error('تغییر گذرواژه ناموفق بود');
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
      <div class="flex flex-col items-center gap-1 text-center">
        <BrandLogo variant="stacked" />
        <p class="text-sm text-primary-350">فراموشی گذرواژه</p>
      </div>

      <form
        v-if="step === 'send'"
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="handleSendCode"
      >
        <div class="flex flex-col gap-1.5">
          <label for="phoneNumber" class="text-sm font-medium text-primary-400">
            شماره موبایل خود را وارد کنید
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

        <p v-if="message" class="text-xs text-green-600 text-center">{{ message }}</p>
        <p v-if="errorMessage" class="text-xs text-red-500 text-center">{{ errorMessage }}</p>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          {{ isLoading ? 'در حال ارسال...' : 'ارسال کد' }}
        </button>
      </form>

      <form
        v-else
        class="flex flex-col gap-4"
        novalidate
        @submit.prevent="handleResetPassword"
      >
        <div class="flex flex-col gap-1.5">
          <label for="code" class="text-sm font-medium text-primary-400">
            کد تایید
          </label>
          <input
            id="code"
            v-model="code"
            name="code"
            type="text"
            inputmode="numeric"
            dir="ltr"
            maxlength="6"
            placeholder="123456"
            required
            class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-center text-base tracking-widest text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
          />
        </div>

        <div class="flex flex-col gap-1.5">
          <label for="newPassword" class="text-sm font-medium text-primary-400">
            گذرواژه جدید
          </label>
          <PasswordInput
            id="newPassword"
            v-model="newPassword"
            name="newPassword"
            autocomplete="new-password"
            :min-length="MIN_PASSWORD_LENGTH"
            :force-validate="resetSubmitted"
            required
          />
        </div>

        <p v-if="errorMessage" class="text-xs text-red-500 text-center">{{ errorMessage }}</p>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          {{ isLoading ? 'در حال ثبت...' : 'تغییر گذرواژه' }}
        </button>
      </form>

      <p class="text-center text-sm text-primary-400">
        بازگشت به
        <NuxtLink :to="loginLink" class="font-semibold text-accent-500 hover:underline">
          صفحه ورود
        </NuxtLink>
      </p>
    </div>
  </div>
</template>
