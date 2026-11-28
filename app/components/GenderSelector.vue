<script lang="ts" setup>
import type { UserGender } from '~~/shared/types';

defineProps<{
  modelValue: UserGender | '';
  id?: string;
  disabled?: boolean;
}>();

const emit = defineEmits<{
  'update:modelValue': [value: UserGender];
}>();

const OPTIONS: { value: UserGender; label: string; fullWidth?: boolean }[] = [
  { value: 'male', label: 'مرد' },
  { value: 'female', label: 'زن' },
  { value: 'prefer_not_to_say', label: 'ترجیح میدهم اعلام نکنم', fullWidth: true },
];
</script>

<template>
  <div
    :id="id"
    role="radiogroup"
    aria-label="جنسیت"
    class="grid grid-cols-2 gap-2"
  >
    <button
      v-for="option in OPTIONS"
      :key="option.value"
      type="button"
      role="radio"
      :disabled="disabled"
      :aria-checked="modelValue === option.value"
      class="cursor-pointer rounded-xl border px-3 py-2.5 text-sm font-medium transition-all duration-200 active:scale-[0.98] disabled:cursor-not-allowed disabled:opacity-60"
      :class="[
        option.fullWidth ? 'col-span-2' : '',
        modelValue === option.value
          ? 'border-accent-500 bg-accent-500/10 text-accent-600 dark:text-accent-400 ring-1 ring-accent-500 font-semibold'
          : 'border-box-300 bg-box-secondary text-primary-500 hover:bg-box-tertiary',
      ]"
      @click="emit('update:modelValue', option.value)"
    >
      {{ option.label }}
    </button>
  </div>
</template>
