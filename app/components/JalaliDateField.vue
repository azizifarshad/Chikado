<script lang="ts" setup>
import { computed, ref } from 'vue';
import IconCalendar from '~icons/mdi/calendar-month-outline';
import { formatJFull, isoToJ, jToIso, type JDate } from '~/utils/jalali';

const props = withDefaults(
  defineProps<{
    modelValue: string;
    id?: string;
    placeholder?: string;
    defaultFocus?: { jy: number; jm: number };
    showToday?: boolean;
    disabled?: boolean;
    minDate?: JDate | null;
    maxDate?: JDate | null;
  }>(),
  {
    id: undefined,
    placeholder: 'انتخاب تاریخ',
    defaultFocus: () => ({ jy: 1375, jm: 1 }),
    showToday: false,
    disabled: false,
    minDate: null,
    maxDate: null,
  },
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
}>();

const open = ref(false);

const selectedJDate = computed<JDate | null>(() => isoToJ(props.modelValue));
const pickerFocus = computed(() => selectedJDate.value ?? props.defaultFocus);
const displayLabel = computed(() =>
  selectedJDate.value ? formatJFull(selectedJDate.value) : props.placeholder,
);

function openPicker() {
  if (props.disabled) return;
  open.value = true;
}

function onSelect(day: JDate) {
  emit('update:modelValue', jToIso(day));
  open.value = false;
}
</script>

<template>
  <div>
    <button
      :id="id"
      type="button"
      :disabled="disabled"
      class="flex w-full cursor-pointer items-center justify-between rounded-xl border border-box-300 bg-box-secondary px-4 py-3 text-sm outline-none transition-all duration-200 focus:border-accent-500 focus:ring-1 focus:ring-accent-500 disabled:cursor-not-allowed disabled:opacity-60"
      :aria-label="placeholder"
      @click="openPicker"
    >
      <span :class="selectedJDate ? 'text-primary-500' : 'text-primary-350'">
        {{ displayLabel }}
      </span>
      <IconCalendar class="h-4 w-4 flex-shrink-0 text-primary-400" />
    </button>

    <JalaliDatePicker
      v-model:open="open"
      :selected="selectedJDate"
      :focus="pickerFocus"
      :show-today="showToday"
      :min-date="minDate"
      :max-date="maxDate"
      @select="onSelect"
    />
  </div>
</template>
