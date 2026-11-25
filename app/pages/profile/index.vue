<script lang="ts" setup>
// آدرس قدیمی /profile → صفحه اصلی (پروفایل)
definePageMeta({
  middleware: () => navigateTo('/', { replace: true }),
});
</script>

<template>
  <div />
</template>
