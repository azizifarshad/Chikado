<script lang="ts" setup>
import { computed, ref } from 'vue';
import { validateInstagramUsername } from '~/utils/username';

const props = withDefaults(
  defineProps<{
    modelValue: string;
    id?: string;
    name?: string;
    placeholder?: string;
    required?: boolean;
    forceValidate?: boolean;
  }>(),
  {
    id: 'username',
    name: 'username',
    placeholder: 'ali.reza_98',
    required: false,
    forceValidate: false,
  }
);

const emit = defineEmits<{
  'update:modelValue': [value: string];
}>();

const touched = ref(false);

const validationError = computed(() => {
  if (!props.forceValidate && !touched.value && !props.modelValue) {
    return null;
  }
  return validateInstagramUsername(props.modelValue);
});

function handleInput(event: Event) {
  touched.value = true;
  const raw = (event.target as HTMLInputElement).value;
  emit('update:modelValue', raw.toLowerCase());
}
</script>

<template>
  <div class="flex flex-col gap-1">
    <div
      dir="ltr"
      class="flex items-center rounded-xl border bg-box-secondary px-3.5 transition-all duration-200 focus-within:ring-1"
      :class="
        validationError
          ? 'border-red-500 focus-within:border-red-500 focus-within:ring-red-500'
          : 'border-box-300 focus-within:border-accent-500 focus-within:ring-accent-500'
      "
    >
      <span class="select-none text-sm font-semibold text-primary-400">@</span>
      <input
        :id="id"
        :name="name"
        :value="modelValue"
        type="text"
        dir="ltr"
        autocapitalize="none"
        autocorrect="off"
        spellcheck="false"
        autocomplete="username"
        :placeholder="placeholder"
        :required="required"
        class="min-w-0 flex-1 bg-transparent py-3 pl-1.5 text-left text-sm text-primary-500 outline-none placeholder:text-primary-350"
        @input="handleInput"
        @blur="touched = true"
      />
    </div>

    <p v-if="validationError" class="text-[11px] leading-4 text-red-500">
      {{ validationError }}
    </p>
    <p v-else class="text-[11px] leading-4 text-primary-350">
      فقط حروف انگلیسی، اعداد، نقطه (.) و آندرلاین (_) — بین ۳ تا ۳۰ کاراکتر (شروع با عدد یا نقطه مجاز نیست)
    </p>
  </div>
</template>
