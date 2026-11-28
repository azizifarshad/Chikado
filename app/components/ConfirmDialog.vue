<script lang="ts" setup>
withDefaults(
  defineProps<{
    open: boolean;
    title: string;
    message: string;
    confirmText?: string;
    cancelText?: string;
    busy?: boolean;
    destructive?: boolean;
  }>(),
  {
    confirmText: 'تایید',
    cancelText: 'انصراف',
    busy: false,
    destructive: true,
  }
);

const emit = defineEmits<{
  confirm: [];
  cancel: [];
}>();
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
        @click.self="emit('cancel')"
      >
        <div
          dir="rtl"
          role="alertdialog"
          aria-modal="true"
          class="w-full max-w-sm rounded-3xl border border-box-300 bg-box-primary p-6 shadow-2xl"
        >
          <h3 class="text-base font-bold text-primary-700">{{ title }}</h3>
          <p class="mt-2 text-xs leading-6 text-primary-400">{{ message }}</p>

          <div class="mt-5 flex gap-2.5">
            <button
              type="button"
              :disabled="busy"
              class="flex-1 cursor-pointer rounded-full py-2.5 text-xs font-semibold text-white transition active:scale-95 disabled:opacity-50"
              :class="
                destructive
                  ? 'bg-red-600 hover:bg-red-700'
                  : 'bg-accent-500 hover:bg-accent-600'
              "
              @click="emit('confirm')"
            >
              {{ confirmText }}
            </button>
            <button
              type="button"
              :disabled="busy"
              class="flex-1 cursor-pointer rounded-full border border-box-300 bg-box-secondary py-2.5 text-xs font-medium text-primary-600 transition hover:bg-box-tertiary active:scale-95 disabled:opacity-50"
              @click="emit('cancel')"
            >
              {{ cancelText }}
            </button>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
