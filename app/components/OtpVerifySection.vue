<script lang="ts" setup>
import { ref } from 'vue';
import IconPencil from '~icons/mdi/pencil-outline';
import { toEnglishDigits } from '~/utils/username';

withDefaults(
  defineProps<{
    phoneNumber: string;
    modelValue: string;
    cooldownSeconds: number;
    loading?: boolean;
    resending?: boolean;
    errorMessage?: string;
    submitLabel?: string;
    codeLabel?: string;
    subtitle?: string;
  }>(),
  {
    loading: false,
    resending: false,
    errorMessage: '',
    submitLabel: 'تایید و ورود',
    codeLabel: 'کد تایید',
    subtitle: '',
  }
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
  'confirm-edit-phone': [];
  resend: [];
}>();

const editConfirmOpen = ref(false);

function handleCodeInput(event: Event) {
  const el = event.target as HTMLInputElement;
  const digits = toEnglishDigits(el.value).replace(/\D+/g, '').slice(0, 6);
  if (el.value !== digits) el.value = digits;
  emit('update:modelValue', digits);
}

function confirmEditPhone() {
  editConfirmOpen.value = false;
  emit('confirm-edit-phone');
}
</script>

<template>
  <div class="flex flex-col gap-4">
    <p v-if="subtitle" class="text-center text-xs text-primary-400">
      {{ subtitle }}
    </p>

    <!-- Locked phone number with pencil edit button -->
    <div class="flex flex-col gap-1.5">
      <span class="text-sm font-medium text-primary-400">شماره موبایل</span>
      <div
        class="flex items-center justify-between gap-2 rounded-xl border border-box-300 bg-box-secondary/80 px-3.5 py-2.5"
      >
        <span
          dir="ltr"
          class="text-sm font-semibold tracking-wide text-primary-500 tabular-nums select-all"
        >
          {{ phoneNumber }}
        </span>
        <button
          type="button"
          :disabled="loading || resending"
          class="flex h-8 w-8 flex-shrink-0 cursor-pointer items-center justify-center rounded-lg border border-box-300 bg-box-primary text-primary-400 transition hover:border-accent-400 hover:text-accent-500 active:scale-95 disabled:cursor-not-allowed disabled:opacity-50"
          aria-label="ویرایش شماره موبایل"
          title="ویرایش شماره موبایل"
          @click="editConfirmOpen = true"
        >
          <IconPencil class="h-4 w-4" />
        </button>
      </div>
    </div>

    <!-- OTP code input -->
    <div class="flex flex-col gap-1.5">
      <label for="otpCode" class="text-sm font-medium text-primary-400">
        {{ codeLabel }}
      </label>
      <input
        id="otpCode"
        :value="modelValue"
        name="otpCode"
        type="text"
        inputmode="numeric"
        autocomplete="one-time-code"
        dir="ltr"
        maxlength="6"
        placeholder="123456"
        required
        class="w-full rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-center text-base tracking-widest text-primary-500 outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
        @input="handleCodeInput"
      />
    </div>

    <p v-if="errorMessage" class="text-center text-xs text-red-500">
      {{ errorMessage }}
    </p>

    <!-- Resend OTP button / 90s countdown -->
    <div class="flex items-center justify-center">
      <button
        v-if="cooldownSeconds <= 0"
        type="button"
        :disabled="resending || loading"
        class="cursor-pointer text-xs font-semibold text-accent-500 transition hover:underline disabled:cursor-not-allowed disabled:opacity-50"
        @click="emit('resend')"
      >
        {{ resending ? 'در حال ارسال مجدد...' : 'ارسال مجدد کد' }}
      </button>
      <span v-else class="text-xs font-medium text-primary-350 tabular-nums">
        ارسال مجدد کد تا {{ cooldownSeconds.toLocaleString('fa-IR') }} ثانیه دیگر
      </span>
    </div>

    <button
      type="submit"
      :disabled="loading || resending"
      class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white shadow-sm transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60"
    >
      {{ loading ? 'در حال بررسی...' : submitLabel }}
    </button>

    <ClientOnly>
      <ConfirmDialog
        :open="editConfirmOpen"
        title="ویرایش شماره موبایل"
        :message="`آیا مطمئن هستید می‌خواهید شماره ${phoneNumber} را ویرایش کنید؟`"
        confirm-text="بله، ویرایش شماره"
        cancel-text="انصراف"
        :destructive="false"
        @confirm="confirmEditPhone"
        @cancel="editConfirmOpen = false"
      />
    </ClientOnly>
  </div>
</template>
