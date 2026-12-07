<script setup lang="ts">
const { initTheme } = useTheme();
const isAdminApp = useRuntimeConfig().public.appTarget === 'admin';

onMounted(() => {
  initTheme();
});
</script>

<template>
  <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>
  <template v-if="!isAdminApp">
    <PwaInstallBanner />
    <PushPromptModal />
  </template>
</template>
