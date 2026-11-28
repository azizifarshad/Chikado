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
    class="inline-flex flex-col items-center gap-1.5"
  >
    <img
      src="/images/logo.png"
      alt="لوگوی چیکادو"
      class="h-14 w-14 object-contain drop-shadow-sm"
      width="56"
      height="56"
    />
    <span class="text-2xl font-extrabold tracking-tight text-accent-500">
      Chikado
    </span>
  </span>

  <span
    v-else
    class="inline-flex items-center gap-2"
  >
    <img
      src="/images/logo.png"
      alt="لوگوی چیکادو"
      class="h-8 w-8 object-contain"
      width="32"
      height="32"
    />
    <span class="text-xl font-bold tracking-tight text-accent-500">
      Chikado
    </span>
  </span>
</template>
