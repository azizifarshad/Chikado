<script lang="ts" setup>
import type { WishlistItemDetailResponse, WishlistVisibility } from '~~/shared/types';

const route = useRoute();
const auth = useAuth();
const { updateItem, deleteItem } = useWishlist();
const notify = useNotify();
const goBack = useGoBack('/profile/wishlist');
const itemId = String(route.params.itemId);
const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;

if (!auth.user.value) {
  await auth.fetchMe();
}
const ownerId = auth.user.value?.id;

const { data: res, error, refresh } = await useFetch<WishlistItemDetailResponse>(
  () => `/api/v1/users/${ownerId}/wishlist/${itemId}`,
  { credentials: 'include', headers, immediate: Boolean(ownerId) }
);

if (error.value || !res.value) {
  throw createError({
    statusCode: 404,
    statusMessage: 'کادو پیدا نشد',
    fatal: true,
  });
}

const editOpen = ref(false);
const busy = ref(false);

async function onMove(target: WishlistVisibility) {
  if (busy.value) return;
  busy.value = true;
  try {
    const updated = await updateItem(itemId, { visibility: target });
    if (!updated) {
      notify.error('انتقال کادو انجام نشد');
      return;
    }
    await refresh();
    await refreshNuxtData();
    notify.success(
      target === 'followers'
        ? 'کادو به لیست اصلی (فالوئرها) منتقل شد'
        : 'کادو به لیست کلوز فرند منتقل شد'
    );
  } finally {
    busy.value = false;
  }
}

async function onDelete() {
  if (busy.value) return;
  busy.value = true;
  try {
    const ok = await deleteItem(itemId);
    if (!ok) {
      notify.error('حذف کادو انجام نشد');
      return;
    }
    const backList = res.value?.visibility ?? 'followers';
    await refreshNuxtData();
    notify.success('کادو حذف شد');
    await navigateTo(`/profile/wishlist?list=${backList}`, { replace: true });
  } finally {
    busy.value = false;
  }
}

async function onSaved() {
  await refresh();
}
</script>

<template>
  <div>
    <WishlistItemView
      v-if="res"
      is-owner
      :item="res.item"
      :visibility="res.visibility"
      :wishlist-title="res.wishlistTitle"
      :busy="busy"
      @back="goBack"
      @edit="editOpen = true"
      @delete="onDelete"
      @move="onMove"
    />

    <AddWishlistItemModal
      v-if="editOpen && res"
      :edit-item="{ item: res.item, visibility: res.visibility }"
      @close="editOpen = false"
      @saved="onSaved"
    />
  </div>
</template>
