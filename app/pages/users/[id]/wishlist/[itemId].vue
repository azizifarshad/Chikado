<script lang="ts" setup>
import type { WishlistEntry, WishlistItemDetailResponse } from '~~/shared/types';
import { buildAuthRoute } from '~/utils/authRedirect';

const route = useRoute();
const auth = useAuth();
const notify = useNotify();
const { currentUserId } = useUsers();
const { setReserve, lastActionError } = useWishlist();

const id = route.params.id as string;
const itemId = String(route.params.itemId);
const goBack = useGoBack(`/users/${id}/wishlist`);

if (currentUserId.value && id === currentUserId.value) {
  await navigateTo(`/profile/wishlist/${itemId}`, { replace: true });
}

const { data: res, error } = await useApiFetch<WishlistItemDetailResponse>(
  `/api/v1/users/${id}/wishlist/${itemId}`
);

if (error.value || !res.value) {
  const status = (error.value as { statusCode?: number } | null)?.statusCode;
  if (!auth.isAuthenticated.value && status === 401) {
    await navigateTo(buildAuthRoute('/login', route.fullPath), { replace: true });
  } else {
    throw createError({
      statusCode: status === 403 ? 403 : 404,
      statusMessage:
        status === 403
          ? 'شما به این کادو دسترسی ندارید'
          : 'کادو پیدا نشد',
      fatal: true,
    });
  }
}

const item = ref<WishlistEntry>(structuredClone(res.value?.item ?? ({} as WishlistEntry)));
const reserveBusy = ref(false);

async function onReserve(targetDate: string) {
  if (reserveBusy.value) return;
  reserveBusy.value = true;
  try {
    const result = await setReserve(id, item.value.id, true, targetDate);
    if (!result) {
      notify.error(lastActionError.value ?? 'رزرو کادو انجام نشد.');
      return;
    }

    const wasAlreadyReservedByMe = Boolean(item.value.reservedByMe);
    item.value.reservedByMe = result.reservedByMe;
    item.value.isReserved = result.isReserved;
    item.value.reservationDate = result.reservationDate ?? targetDate;
    item.value.reservedBy = undefined;
    notify.success(wasAlreadyReservedByMe ? 'تاریخ رزرو کادو ویرایش شد.' : 'کادو با موفقیت رزرو شد.');
  } finally {
    reserveBusy.value = false;
  }
}

async function onCancelReserve() {
  if (reserveBusy.value) return;
  reserveBusy.value = true;
  try {
    const result = await setReserve(id, item.value.id, false);
    if (!result) {
      notify.error(lastActionError.value ?? 'لغو رزرو انجام نشد.');
      return;
    }

    item.value.reservedByMe = result.reservedByMe;
    item.value.isReserved = result.isReserved;
    item.value.reservationDate = null;
    item.value.reservedBy = undefined;
    notify.info('رزرو کادو لغو شد.');
  } finally {
    reserveBusy.value = false;
  }
}
</script>

<template>
  <WishlistItemView
    v-if="res"
    :is-owner="false"
    :is-guest="!auth.isAuthenticated.value"
    :item="item"
    :busy="reserveBusy"
    @back="goBack"
    @reserve="onReserve"
    @cancel-reserve="onCancelReserve"
    @require-auth="navigateTo(buildAuthRoute('/login', route.fullPath))"
  />
</template>
