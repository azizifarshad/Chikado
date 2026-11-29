<script lang="ts" setup>
withDefaults(
  defineProps<{
    variant?: 'inline' | 'stacked';
  }>(),
  {
    variant: 'inline',
  }
);
</script>

<template>
  <span
    v-if="variant === 'stacked'"
    class="inline-flex flex-col items-center gap-2"
  >
    <img
      src="/images/logo.png"
      alt="چیکادو"
      class="h-20 w-20 object-contain drop-shadow-sm"
      width="80"
      height="80"
    />
    <img
      src="/images/wordmark-light.png"
      alt="چیکادو"
      class="h-9 w-auto object-contain dark:hidden"
      width="75"
      height="36"
    />
    <img
      src="/images/wordmark-dark.png"
      alt="چیکادو"
      class="hidden h-9 w-auto object-contain dark:block"
      width="75"
      height="36"
    />
  </span>

  <span
    v-else
    class="inline-flex items-center gap-2"
  >
    <img
      src="/images/logo.png"
      alt="چیکادو"
      class="h-10 w-10 sm:h-11 sm:w-11 object-contain"
      width="44"
      height="44"
    />
    <img
      src="/images/wordmark-light.png"
      alt="چیکادو"
      class="h-6 sm:h-7 w-auto object-contain dark:hidden"
      width="58"
      height="28"
    />
    <img
      src="/images/wordmark-dark.png"
      alt="چیکادو"
      class="hidden h-6 sm:h-7 w-auto object-contain dark:block"
      width="58"
      height="28"
    />
  </span>
</template>
