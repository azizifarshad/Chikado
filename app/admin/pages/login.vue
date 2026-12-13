<script lang="ts" setup>
import IconShield from '~icons/mdi/shield-account-outline';
import {
  analyzeLoginIdentifier,
  createSanitizedInputHandlers,
  sanitizeLoginIdentifierInput,
} from '~/utils/username';

definePageMeta({
  layout: 'admin',
});

const identifier = ref('');
const password = ref('');
const isLoading = ref(false);
const errorMessage = ref('');
const identifierSubmitted = ref(false);

const notify = useNotify();
const auth = useAuth();

onMounted(async () => {
  if (!auth.isAuthenticated.value && auth.hasSessionHint()) {
    const recovered = await auth.refreshSession();
    if (recovered?.role === 'Admin') {
      await navigateTo('/', { replace: true });
    }
  }
});

const identifierInfo = computed(() => analyzeLoginIdentifier(identifier.value));
const identifierError = computed(() =>
  identifierSubmitted.value ? identifierInfo.value.submitError : identifierInfo.value.liveError
);

const { onInput: handleIdentifierInput, onPaste: handleIdentifierPaste } =
  createSanitizedInputHandlers(identifier, sanitizeLoginIdentifierInput, () => {
    errorMessage.value = '';
  });

async function handleAdminLogin() {
  identifierSubmitted.value = true;
  if (identifierInfo.value.submitError || !password.value || isLoading.value) return;

  isLoading.value = true;
  errorMessage.value = '';

  try {
    const res = await auth.loginAdminWithPassword({
      identifier: identifierInfo.value.normalized,
      password: password.value,
    });

    if (res.success && res.user?.role === 'Admin') {
      notify.success('به پنل مدیریت خوش آمدید!');
      await navigateTo('/', { replace: true });
    }
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    errorMessage.value = fetchErr?.data?.message || 'ورود به پنل مدیریت ناموفق بود.';
    notify.error(errorMessage.value);
  } finally {
    isLoading.value = false;
  }
}
</script>

<template>
  <div class="flex flex-1 items-center justify-center bg-background-secondary px-4 py-10">
    <div
      class="flex w-full max-w-sm sm:max-w-md flex-col gap-6 rounded-3xl border border-box-300 bg-box-primary p-6 sm:p-8 shadow-xl transition-colors duration-300"
    >
      <div class="flex flex-col items-center text-center">
        <BrandLogo variant="stacked" />
        <div
          class="mt-4 inline-flex items-center gap-1.5 rounded-full border border-accent-500/30 bg-accent-500/10 px-3 py-1 text-xs font-bold text-accent-500"
        >
          <IconShield class="h-4 w-4" />
          <span>ورود به پنل مدیریت</span>
        </div>
        <p class="mt-2 text-xs text-primary-400">
          فقط مدیران سیستم مجاز به ورود در این دامنه هستند.
        </p>
      </div>

      <form class="flex flex-col gap-4" novalidate @submit.prevent="handleAdminLogin">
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

        <p v-if="errorMessage" class="rounded-xl bg-red-500/10 px-3 py-2 text-center text-xs font-medium text-red-500">
          {{ errorMessage }}
        </p>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full cursor-pointer rounded-full bg-accent-500 py-3 text-sm font-semibold text-white transition-all duration-200 hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60 shadow-sm"
        >
          {{ isLoading ? 'در حال بررسی...' : 'ورود به پنل' }}
        </button>
      </form>
    </div>
  </div>
</template>
