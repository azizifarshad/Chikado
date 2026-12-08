<script setup lang="ts">
const { theme, initTheme } = useTheme();
const isAdminApp = useRuntimeConfig().public.appTarget === 'admin';

useServerHead({
  htmlAttrs: {
    class: () => (theme.value === 'dark' ? 'dark' : undefined),
  },
  meta: [
    {
      key: 'theme-color',
      name: 'theme-color',
      content: () => (theme.value === 'dark' ? '#050506' : '#ffffff'),
    },
  ],
});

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
