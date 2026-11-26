<script lang="ts" setup>
import type { Contact } from '~~/shared/types';

const props = defineProps<{
  contact: Contact | null;
  mode: 'edit' | 'delete';
}>();

const emit = defineEmits<{
  (e: 'close'): void;
  (e: 'save', name: string): void;
  (e: 'confirm-delete'): void;
}>();

const name = ref('');
watch(
  () => props.contact,
  (c) => (name.value = c?.name ?? ''),
  { immediate: true }
);
</script>

<template>
  <ClientOnly>
    <Teleport to="body">
      <div
        v-if="contact"
      class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/40 p-0 sm:p-4 backdrop-blur-sm"
      @click.self="emit('close')"
    >
      <div
        class="w-full sm:max-w-md rounded-t-3xl sm:rounded-3xl border border-box-300 bg-background-secondary p-5 pb-8 sm:p-6 shadow-2xl transition-all"
        role="dialog"
        aria-modal="true"
      >
        <template v-if="mode === 'edit'">
          <h2 class="text-base sm:text-lg font-bold text-primary-700">ویرایش مخاطب</h2>
          <p class="mt-1 text-xs text-primary-400" dir="ltr" style="text-align: right">
            {{ contact.username }}
          </p>

          <input
            v-model="name"
            type="text"
            maxlength="40"
            placeholder="نام مخاطب"
            class="mt-4 w-full rounded-2xl border border-box-300 bg-box-primary px-4 py-3 text-sm text-primary-700 outline-none transition focus:border-accent-500 focus:ring-1 focus:ring-accent-500"
            @keyup.enter="name.trim() && emit('save', name)"
          />

          <div class="mt-5 flex gap-3">
            <button
              type="button"
              class="flex-1 rounded-full bg-black py-3 text-sm font-medium text-white transition active:scale-95 hover:bg-neutral-800 disabled:opacity-40"
              :disabled="!name.trim()"
              @click="emit('save', name)"
            >
              ذخیره
            </button>
            <button
              type="button"
              class="flex-1 rounded-full border border-box-300 bg-box-primary py-3 text-sm font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95"
              @click="emit('close')"
            >
              انصراف
            </button>
          </div>
        </template>

        <template v-else>
          <h2 class="text-base sm:text-lg font-bold text-primary-700">
            حذف {{ contact.name }}؟
          </h2>
          <p class="mt-1 text-sm text-primary-400">
            از لیست مخاطبین شما حذف می‌شود. دنبال کردن او تغییری نمی‌کند.
          </p>
          <div class="mt-5 flex gap-3">
            <button
              type="button"
              class="flex-1 rounded-full bg-red-600 py-3 text-sm font-medium text-white transition active:scale-95 hover:bg-red-700"
              @click="emit('confirm-delete')"
            >
              حذف مخاطب
            </button>
            <button
              type="button"
              class="flex-1 rounded-full border border-box-300 bg-box-primary py-3 text-sm font-medium text-primary-500 transition hover:bg-box-secondary active:scale-95"
              @click="emit('close')"
            >
              انصراف
            </button>
          </div>
        </template>
      </div>
    </div>
  </Teleport>
</ClientOnly>
</template>
