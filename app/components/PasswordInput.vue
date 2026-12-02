<script lang="ts" setup>
import { computed, ref } from 'vue';
import IconEye from '~icons/mdi/eye-outline';
import IconEyeOff from '~icons/mdi/eye-off-outline';
import { validatePassword } from '~/utils/password';

const props = withDefaults(
  defineProps<{
    modelValue: string;
    id?: string;
    name?: string;
    autocomplete?: string;
    placeholder?: string;
    required?: boolean;
    minLength?: number;
    forceValidate?: boolean;
    error?: string | null;
  }>(),
  {
    id: undefined,
    name: undefined,
    autocomplete: undefined,
    placeholder: '',
    required: false,
    minLength: undefined,
    forceValidate: false,
    error: null,
  }
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
}>();

const visible = ref(false);
const touched = ref(false);

const validationError = computed(() => {
  if (props.error) {
    return props.error;
  }
  if (props.minLength == null) {
    return null;
  }
  if (!props.forceValidate && (!touched.value || !props.modelValue)) {
    return null;
  }
  return validatePassword(props.modelValue, props.minLength);
});

function handleInput(event: Event) {
  touched.value = true;
  emit('update:modelValue', (event.target as HTMLInputElement).value);
}
</script>

<template>
  <div class="flex flex-col gap-1">
    <div
      class="flex items-center rounded-xl border bg-box-secondary transition-all duration-200 focus-within:ring-1"
      :class="
        validationError
          ? 'border-red-500 focus-within:border-red-500 focus-within:ring-red-500'
          : 'border-box-300 focus-within:border-accent-500 focus-within:ring-accent-500'
      "
    >
      <input
        :id="id"
        :name="name"
        :value="modelValue"
        :type="visible ? 'text' : 'password'"
        :autocomplete="autocomplete"
        :placeholder="placeholder"
        :required="required"
        class="min-w-0 flex-1 bg-transparent py-3 pr-4 pl-2 text-sm text-primary-500 outline-none placeholder:text-primary-350"
        @input="handleInput"
        @blur="touched = true"
      />
      <button
        type="button"
        class="ml-1.5 flex h-9 w-9 shrink-0 cursor-pointer items-center justify-center rounded-lg text-primary-400 transition hover:bg-box-tertiary/60 hover:text-primary-600"
        :aria-label="visible ? 'مخفی کردن گذرواژه' : 'نمایش گذرواژه'"
        :aria-pressed="visible"
        @click="visible = !visible"
      >
        <IconEyeOff v-if="visible" class="h-5 w-5" />
        <IconEye v-else class="h-5 w-5" />
      </button>
    </div>

    <p v-if="validationError" class="text-[11px] leading-4 text-red-500">
      {{ validationError }}
    </p>
  </div>
</template>
