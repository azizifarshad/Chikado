<script lang="ts" setup>
import IconClose from '~icons/mdi/close';
import IconCopy from '~icons/mdi/content-copy';
import IconCheck from '~icons/mdi/check';
import IconShare from '~icons/mdi/share-variant-outline';
import IconAccountPlus from '~icons/mdi/account-plus-outline';

const props = defineProps<{
  open: boolean;
  userId: string;
  userName: string;
  username: string;
}>();

const emit = defineEmits<{
  close: [];
}>();

const notify = useNotify();
const config = useRuntimeConfig();
const copied = ref(false);
let copiedTimer: ReturnType<typeof setTimeout> | null = null;

const inviteUrl = computed(() => {
  const origin = import.meta.client
    ? window.location.origin
    : (config.public.webUrl || '').replace(/\/+$/, '');
  return `${origin}/users/${props.userId}`;
});

const shareMessage = computed(
  () =>
    `سلام! پروفایل من رو در چیکادو ببین و فهرست هدیه‌های من رو دنبال کن:\n${inviteUrl.value}`
);

function markCopied() {
  copied.value = true;
  if (copiedTimer) {
    clearTimeout(copiedTimer);
  }
  copiedTimer = setTimeout(() => {
    copied.value = false;
  }, 2500);
}

async function copyText(text: string): Promise<boolean> {
  if (!import.meta.client) return false;

  try {
    if (navigator.clipboard && typeof navigator.clipboard.writeText === 'function') {
      await navigator.clipboard.writeText(text);
      return true;
    }
  } catch {
    // Fallback below for non-secure contexts or restricted webviews
  }

  try {
    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.setAttribute('readonly', '');
    textarea.style.position = 'fixed';
    textarea.style.opacity = '0';
    textarea.style.pointerEvents = 'none';
    document.body.appendChild(textarea);
    textarea.select();
    const ok = document.execCommand('copy');
    document.body.removeChild(textarea);
    return ok;
  } catch {
    return false;
  }
}

async function handleCopyLink() {
  const ok = await copyText(inviteUrl.value);
  if (ok) {
    markCopied();
    notify.success('لینک دعوت کپی شد');
    return;
  }
  notify.error('کپی خودکار انجام نشد؛ لینک را دستی انتخاب و کپی کنید');
}

async function handleShare() {
  if (!import.meta.client) return;

  if (typeof navigator.share === 'function') {
    try {
      await navigator.share({
        title: `دعوت به پروفایل ${props.userName} در چیکادو`,
        text: `سلام! پروفایل من رو در چیکادو ببین و فهرست هدیه‌های من رو دنبال کن:`,
        url: inviteUrl.value,
      });
      return;
    } catch (err: unknown) {
      const name = err instanceof Error ? err.name : '';
      if (name === 'AbortError') {
        return;
      }
      // Fall back to copying invite text if Web Share fails
    }
  }

  const ok = await copyText(shareMessage.value);
  if (ok) {
    markCopied();
    notify.success('متن و لینک دعوت کپی شد');
    return;
  }
  notify.error('امکان اشتراک‌گذاری خودکار وجود ندارد؛ لینک را کپی کنید');
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && props.open) {
    emit('close');
  }
}

onMounted(() => {
  window.addEventListener('keydown', handleKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener('keydown', handleKeydown);
  if (copiedTimer) {
    clearTimeout(copiedTimer);
  }
});

watch(
  () => props.open,
  (isOpen) => {
    if (!isOpen) {
      copied.value = false;
    }
  }
);
</script>

<template>
  <Teleport to="body">
    <Transition
      enter-active-class="transition-opacity duration-150"
      leave-active-class="transition-opacity duration-150"
      enter-from-class="opacity-0"
      leave-to-class="opacity-0"
    >
      <div
        v-if="open"
        class="fixed inset-0 z-[120] flex items-center justify-center bg-black/45 p-4 backdrop-blur-sm"
        @click.self="emit('close')"
      >
        <div
          dir="rtl"
          role="dialog"
          aria-modal="true"
          aria-labelledby="invite-profile-title"
          class="w-full max-w-md rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
        >
          <div class="flex items-start justify-between gap-3">
            <div class="flex items-center gap-3">
              <div
                class="flex h-11 w-11 flex-shrink-0 items-center justify-center rounded-2xl bg-accent-100 text-accent-500"
              >
                <IconAccountPlus class="h-5 w-5" />
              </div>
              <div>
                <h3 id="invite-profile-title" class="text-base font-bold text-primary-700">
                  دعوت دوستان به پروفایل
                </h3>
                <p class="mt-0.5 text-xs text-primary-400" dir="ltr">@{{ username }}</p>
              </div>
            </div>

            <button
              type="button"
              aria-label="بستن"
              class="flex h-8 w-8 cursor-pointer items-center justify-center rounded-full text-primary-400 transition hover:bg-box-secondary hover:text-primary-700"
              @click="emit('close')"
            >
              <IconClose class="h-5 w-5" />
            </button>
          </div>

          <p class="mt-4 text-xs leading-6 text-primary-400">
            این لینک اختصاصی را برای دوستانت بفرست. اگر قبلاً در چیکادو ثبت‌نام کرده باشند مستقیم
            پروفایل تو را می‌بینند و اگر عضو نباشند، پس از ثبت‌نام به پروفایل تو هدایت می‌شوند.
          </p>

          <div class="mt-4">
            <label for="invite-profile-link" class="mb-1.5 block text-xs font-medium text-primary-500">
              لینک دعوت اختصاصی شما
            </label>
            <div class="flex items-center gap-2 rounded-2xl border border-box-300 bg-box-secondary p-1.5">
              <input
                id="invite-profile-link"
                type="text"
                readonly
                dir="ltr"
                :value="inviteUrl"
                class="min-w-0 flex-1 bg-transparent px-2.5 py-1.5 text-left text-xs text-primary-600 outline-none select-all"
                @focus="($event.target as HTMLInputElement).select()"
              />
              <button
                type="button"
                aria-label="کپی لینک"
                class="flex h-9 w-9 flex-shrink-0 cursor-pointer items-center justify-center rounded-xl bg-box-primary text-primary-600 shadow-xs transition hover:bg-box-tertiary active:scale-95"
                @click="handleCopyLink"
              >
                <IconCheck v-if="copied" class="h-4 w-4 text-emerald-500" />
                <IconCopy v-else class="h-4 w-4" />
              </button>
            </div>
          </div>

          <div class="mt-5 flex gap-2.5">
            <button
              type="button"
              class="flex flex-1 cursor-pointer items-center justify-center gap-1.5 rounded-full bg-accent-500 py-2.5 text-xs font-semibold text-white shadow-sm transition hover:bg-accent-600 active:scale-95"
              @click="handleShare"
            >
              <IconShare class="h-4 w-4" />
              <span>اشتراک‌گذاری</span>
            </button>
            <button
              type="button"
              class="flex flex-1 cursor-pointer items-center justify-center gap-1.5 rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95"
              @click="handleCopyLink"
            >
              <IconCheck v-if="copied" class="h-4 w-4 text-emerald-500" />
              <IconCopy v-else class="h-4 w-4" />
              <span>{{ copied ? 'کپی شد' : 'کپی لینک' }}</span>
            </button>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
