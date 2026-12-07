<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconShield from '~icons/mdi/shield-account-outline';
import IconLock from '~icons/mdi/lock-reset';
import type { AdminUpdateUserPayload, AdminUserSummary, UserGender } from '~~/shared/types';
import { formatIranPhoneForDisplay } from '~/utils/format';
import { MIN_PASSWORD_LENGTH, validatePassword } from '~/utils/password';
import { normalizeUsername, toEnglishDigits, validateInstagramUsername } from '~/utils/username';

const props = defineProps<{
  open: boolean;
  user: AdminUserSummary | null;
  currentAdminId?: string;
}>();

const emit = defineEmits<{
  close: [];
  updated: [user: AdminUserSummary];
}>();

const { updateUser } = useAdmin();
const notify = useNotify();

const name = ref('');
const username = ref('');
const phoneNumber = ref('');
const birthDate = ref('');
const gender = ref<UserGender>('prefer_not_to_say');
const bio = ref('');
const role = ref<'User' | 'Admin'>('User');
const isPhoneVerified = ref(true);
const newPassword = ref('');

const saving = ref(false);
const submitAttempted = ref(false);
const errorMessage = ref('');

const isSelf = computed(
  () => Boolean(props.user && props.currentAdminId && props.user.id === props.currentAdminId)
);

watch(
  () => [props.open, props.user] as const,
  ([isOpen, target]) => {
    if (!isOpen || !target) {
      errorMessage.value = '';
      submitAttempted.value = false;
      newPassword.value = '';
      return;
    }

    name.value = target.name;
    username.value = target.username;
    phoneNumber.value = formatIranPhoneForDisplay(target.phoneNumber);
    birthDate.value = target.birthDate;
    gender.value = target.gender || 'prefer_not_to_say';
    bio.value = target.bio ?? '';
    role.value = target.role === 'Admin' ? 'Admin' : 'User';
    isPhoneVerified.value = target.isPhoneVerified;
    newPassword.value = '';
    submitAttempted.value = false;
    errorMessage.value = '';
  },
  { immediate: true }
);

function handlePhoneInput(event: Event) {
  errorMessage.value = '';
  const el = event.target as HTMLInputElement;
  let digits = toEnglishDigits(el.value).replace(/\D+/g, '');
  if (digits.startsWith('989') && digits.length >= 12) {
    digits = `0${digits.slice(2)}`;
  }
  digits = digits.slice(0, 11);
  if (el.value !== digits) {
    el.value = digits;
  }
  phoneNumber.value = digits;
}

const passwordError = computed(() => {
  if (!newPassword.value) return null;
  return validatePassword(newPassword.value, MIN_PASSWORD_LENGTH);
});

async function handleSubmit() {
  if (!props.user || saving.value) return;
  submitAttempted.value = true;
  errorMessage.value = '';

  const trimmedName = name.value.trim();
  if (!trimmedName) {
    errorMessage.value = 'اسم نمایشی نمی‌تواند خالی باشد.';
    return;
  }

  const usernameError = validateInstagramUsername(username.value);
  if (usernameError) {
    errorMessage.value = usernameError;
    return;
  }

  const normalizedPhone = toEnglishDigits(phoneNumber.value).replace(/\D+/g, '');
  if (!/^09\d{9}$/.test(normalizedPhone)) {
    errorMessage.value = 'شماره موبایل معتبر ۱۱ رقمی (شروع با 09) وارد کنید.';
    return;
  }

  if (!birthDate.value) {
    errorMessage.value = 'انتخاب تاریخ تولد الزامی است.';
    return;
  }

  if (passwordError.value) {
    errorMessage.value = passwordError.value;
    return;
  }

  const payload: AdminUpdateUserPayload = {
    name: trimmedName,
    username: normalizeUsername(username.value),
    phoneNumber: normalizedPhone,
    birthDate: birthDate.value,
    gender: gender.value,
    bio: bio.value.trim(),
    role: role.value,
    isPhoneVerified: isPhoneVerified.value,
  };

  if (newPassword.value) {
    payload.newPassword = newPassword.value;
  }

  saving.value = true;
  try {
    const updated = await updateUser(props.user.id, payload);
    notify.success('اطلاعات کاربر با موفقیت ذخیره شد.');
    emit('updated', updated);
    emit('close');
  } catch (err: unknown) {
    const fetchErr = err as { data?: { message?: string } };
    const msg = fetchErr?.data?.message || 'خطا در ذخیره تغییرات کاربر.';
    errorMessage.value = msg;
    notify.error(msg);
  } finally {
    saving.value = false;
  }
}

function handleKeyDown(event: KeyboardEvent) {
  if (event.key === 'Escape' && props.open && !saving.value) {
    emit('close');
  }
}

onMounted(() => {
  document.addEventListener('keydown', handleKeyDown);
});

onBeforeUnmount(() => {
  document.removeEventListener('keydown', handleKeyDown);
});
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <div
        v-if="open && user"
        class="fixed inset-0 z-50 flex items-end justify-center bg-black/45 p-0 backdrop-blur-sm sm:items-center sm:p-4"
        @click.self="!saving && emit('close')"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          aria-label="ویرایش اطلاعات کاربر"
          class="flex max-h-[92dvh] w-full flex-col overflow-hidden rounded-t-3xl border border-box-300 bg-box-primary shadow-2xl sm:max-w-xl sm:rounded-3xl"
        >
          <!-- Header -->
          <div class="flex items-center justify-between border-b border-box-300 px-5 py-4">
            <div class="flex min-w-0 items-center gap-3">
              <img
                :src="user.avatar"
                :alt="user.name"
                class="h-11 w-11 flex-shrink-0 rounded-full border border-box-300 object-cover"
              />
              <div class="min-w-0">
                <h2 class="truncate text-base font-bold text-primary-700">
                  ویرایش کاربر: {{ user.name }}
                </h2>
                <span dir="ltr" class="inline-block font-mono text-xs text-primary-400">
                  @{{ user.username }}
                </span>
              </div>
            </div>

            <button
              type="button"
              :disabled="saving"
              class="flex h-9 w-9 flex-shrink-0 cursor-pointer items-center justify-center rounded-full border border-box-300 bg-box-secondary text-primary-500 transition hover:bg-box-tertiary active:scale-90 disabled:opacity-50"
              aria-label="بستن"
              @click="emit('close')"
            >
              <IconClose class="h-5 w-5" />
            </button>
          </div>

          <!-- Form -->
          <form class="flex-1 space-y-4 overflow-y-auto px-5 py-5" novalidate @submit.prevent="handleSubmit">
            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div class="flex flex-col gap-1.5">
                <label for="admin-edit-name" class="text-xs font-semibold text-primary-500">
                  اسم نمایشی
                </label>
                <input
                  id="admin-edit-name"
                  v-model="name"
                  type="text"
                  maxlength="120"
                  :disabled="saving"
                  class="w-full rounded-xl border border-box-300 bg-box-secondary px-3.5 py-2.5 text-sm text-primary-700 outline-none transition focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
                />
              </div>

              <div class="flex flex-col gap-1.5">
                <label for="admin-edit-username" class="text-xs font-semibold text-primary-500">
                  نام کاربری
                </label>
                <UsernameInput
                  id="admin-edit-username"
                  v-model="username"
                  :force-validate="submitAttempted"
                  required
                />
              </div>
            </div>

            <div class="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div class="flex flex-col gap-1.5">
                <label for="admin-edit-phone" class="text-xs font-semibold text-primary-500">
                  شماره موبایل
                </label>
                <input
                  id="admin-edit-phone"
                  :value="phoneNumber"
                  type="tel"
                  inputmode="numeric"
                  dir="ltr"
                  maxlength="11"
                  :disabled="saving"
                  placeholder="09123456789"
                  class="w-full rounded-xl border border-box-300 bg-box-secondary px-3.5 py-2.5 text-left font-mono text-sm text-primary-700 outline-none transition focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
                  @input="handlePhoneInput"
                />
              </div>

              <div class="flex flex-col gap-1.5">
                <label for="admin-edit-birthDate" class="text-xs font-semibold text-primary-500">
                  تاریخ تولد
                </label>
                <JalaliDateField
                  id="admin-edit-birthDate"
                  v-model="birthDate"
                  :disabled="saving"
                />
              </div>
            </div>

            <div class="flex flex-col gap-1.5">
              <span class="text-xs font-semibold text-primary-500">جنسیت</span>
              <GenderSelector v-model="gender" :disabled="saving" />
            </div>

            <div class="flex flex-col gap-1.5">
              <label for="admin-edit-bio" class="text-xs font-semibold text-primary-500">
                بیوگرافی (اختیاری)
              </label>
              <textarea
                id="admin-edit-bio"
                v-model="bio"
                rows="2"
                maxlength="500"
                :disabled="saving"
                placeholder="توضیحات پروفایل کاربر..."
                class="w-full resize-none rounded-xl border border-box-300 bg-box-secondary px-3.5 py-2.5 text-sm text-primary-700 outline-none transition focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
              />
            </div>

            <!-- Role & Verification Controls -->
            <div class="grid grid-cols-1 gap-4 rounded-2xl border border-box-300 bg-box-secondary/60 p-3.5 sm:grid-cols-2">
              <div class="flex flex-col gap-2">
                <div class="flex items-center gap-1.5 text-xs font-semibold text-primary-600">
                  <IconShield class="h-4 w-4 text-accent-500" />
                  <span>نقش کاربر</span>
                </div>
                <div class="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    :disabled="saving || isSelf"
                    class="cursor-pointer rounded-xl border py-2 text-xs font-semibold transition disabled:cursor-not-allowed disabled:opacity-60"
                    :class="
                      role === 'User'
                        ? 'border-accent-500 bg-accent-500/15 text-accent-500'
                        : 'border-box-300 bg-box-primary text-primary-500 hover:bg-box-tertiary'
                    "
                    @click="role = 'User'"
                  >
                    کاربر عادی
                  </button>
                  <button
                    type="button"
                    :disabled="saving"
                    class="cursor-pointer rounded-xl border py-2 text-xs font-semibold transition disabled:cursor-not-allowed disabled:opacity-60"
                    :class="
                      role === 'Admin'
                        ? 'border-accent-500 bg-accent-500/15 text-accent-500'
                        : 'border-box-300 bg-box-primary text-primary-500 hover:bg-box-tertiary'
                    "
                    @click="role = 'Admin'"
                  >
                    مدیر سیستم
                  </button>
                </div>
                <p v-if="isSelf" class="text-[11px] text-primary-400">
                  تغییر نقش حساب خودتان غیرفعال است.
                </p>
              </div>

              <div class="flex flex-col gap-2">
                <span class="text-xs font-semibold text-primary-600">وضعیت تایید موبایل</span>
                <div class="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    :disabled="saving"
                    class="cursor-pointer rounded-xl border py-2 text-xs font-semibold transition disabled:cursor-not-allowed disabled:opacity-60"
                    :class="
                      isPhoneVerified
                        ? 'border-emerald-500 bg-emerald-500/15 text-emerald-600 dark:text-emerald-400'
                        : 'border-box-300 bg-box-primary text-primary-500 hover:bg-box-tertiary'
                    "
                    @click="isPhoneVerified = true"
                  >
                    تایید شده
                  </button>
                  <button
                    type="button"
                    :disabled="saving || isSelf"
                    class="cursor-pointer rounded-xl border py-2 text-xs font-semibold transition disabled:cursor-not-allowed disabled:opacity-60"
                    :class="
                      !isPhoneVerified
                        ? 'border-amber-500 bg-amber-500/15 text-amber-600 dark:text-amber-400'
                        : 'border-box-300 bg-box-primary text-primary-500 hover:bg-box-tertiary'
                    "
                    @click="isPhoneVerified = false"
                  >
                    تایید نشده
                  </button>
                </div>
                <p v-if="isSelf" class="text-[11px] text-primary-400">
                  لغو تایید حساب خودتان مجاز نیست.
                </p>
              </div>
            </div>

            <!-- Password Reset -->
            <div class="flex flex-col gap-1.5 rounded-2xl border border-box-300 bg-box-secondary/40 p-3.5">
              <label for="admin-edit-password" class="flex items-center gap-1.5 text-xs font-semibold text-primary-600">
                <IconLock class="h-4 w-4 text-primary-400" />
                <span>تغییر / ریست گذرواژه (اختیاری)</span>
              </label>
              <PasswordInput
                id="admin-edit-password"
                v-model="newPassword"
                autocomplete="new-password"
                placeholder="در صورت خالی ماندن، گذرواژه فعلی حفظ می‌شود"
                :min-length="MIN_PASSWORD_LENGTH"
                :force-validate="Boolean(newPassword)"
              />
              <p class="text-[11px] text-primary-400">
                با ثبت گذرواژه جدید (حداقل ۶ کاراکتر)، نشست‌های قبلی این کاربر بسته می‌شوند.
              </p>
            </div>

            <p v-if="errorMessage" class="rounded-xl bg-red-500/10 px-3 py-2 text-center text-xs font-medium text-red-500">
              {{ errorMessage }}
            </p>

            <!-- Footer Buttons -->
            <div class="flex gap-2.5 pt-2">
              <button
                type="submit"
                :disabled="saving"
                class="flex-1 cursor-pointer rounded-full bg-accent-500 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95 disabled:cursor-not-allowed disabled:opacity-60"
              >
                {{ saving ? 'در حال ذخیره...' : 'ذخیره تغییرات' }}
              </button>
              <button
                type="button"
                :disabled="saving"
                class="cursor-pointer rounded-full border border-box-300 bg-box-secondary px-5 py-2.5 text-sm font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
                @click="emit('close')"
              >
                انصراف
              </button>
            </div>
          </form>
        </div>
      </div>
    </Teleport>
  </ClientOnly>
</template>
