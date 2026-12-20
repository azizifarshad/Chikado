import type {
  CloseFriendUser,
  CreateWishlistItemInput,
  UpdateWishlistItemInput,
  UserWishlistSummary,
  WishlistData,
  WishlistEntry,
  WishlistItemDetailResponse,
  WishlistLinkPreview,
  WishlistVisibility,
} from '~~/shared/types';
import { extractApiErrorMessage, IMAGE_UPLOAD_TIMEOUT_MS } from '~/utils/imageEditor';

export interface ReserveMutationResult {
  reservedByMe: boolean;
  isReserved: boolean;
  reservationDate?: string | null;
}

export function useWishlist() {
  const lastUploadError = ref<string | null>(null);
  const lastActionError = ref<string | null>(null);

  async function uploadImage(file: File): Promise<string | null> {
    lastUploadError.value = null;
    try {
      const formData = new FormData();
      formData.append('file', file);
      const res = await apiFetch<{ url: string }>('/api/v1/wishlist/upload-image', {
        method: 'POST',
        body: formData,
        timeout: IMAGE_UPLOAD_TIMEOUT_MS,
      });
      return res.url;
    } catch (err: unknown) {
      lastUploadError.value = extractApiErrorMessage(
        err,
        'آپلود عکس انجام نشد؛ لطفاً اتصال اینترنت را بررسی کنید و دوباره تلاش کنید.'
      );
      return null;
    }
  }

  async function getWishlist(
    userId: string,
    visibility?: WishlistVisibility
  ): Promise<WishlistData | null> {
    try {
      return await apiFetch<WishlistData>(`/api/v1/users/${userId}/wishlist`, {
        query: visibility ? { visibility } : undefined,
      });
    } catch {
      return null;
    }
  }

  async function getItem(
    userId: string,
    itemId: string | number
  ): Promise<WishlistItemDetailResponse | null> {
    try {
      return await apiFetch<WishlistItemDetailResponse>(
        `/api/v1/users/${userId}/wishlist/${itemId}`
      );
    } catch {
      return null;
    }
  }

  async function addItem(
    userId: string,
    item: CreateWishlistItemInput
  ): Promise<WishlistEntry | null> {
    lastActionError.value = null;
    try {
      return await apiFetch<WishlistEntry>(`/api/v1/users/${userId}/wishlist`, {
        method: 'POST',
        body: item,
      });
    } catch (err: unknown) {
      lastActionError.value = extractApiErrorMessage(
        err,
        'ثبت کادو انجام نشد؛ لطفاً اتصال اینترنت را بررسی کنید و دوباره تلاش کنید.'
      );
      return null;
    }
  }

  async function updateItem(
    itemId: string,
    item: UpdateWishlistItemInput
  ): Promise<WishlistEntry | null> {
    lastActionError.value = null;
    try {
      return await apiFetch<WishlistEntry>(`/api/v1/wishlist/items/${itemId}`, {
        method: 'PATCH',
        body: item,
      });
    } catch (err: unknown) {
      lastActionError.value = extractApiErrorMessage(
        err,
        'ذخیره تغییرات کادو انجام نشد؛ لطفاً دوباره تلاش کنید.'
      );
      return null;
    }
  }

  async function deleteItem(itemId: string): Promise<boolean> {
    try {
      await apiFetch(`/api/v1/wishlist/items/${itemId}`, {
        method: 'DELETE',
      });
      return true;
    } catch {
      return false;
    }
  }

  async function deleteWishlist(visibility: WishlistVisibility): Promise<boolean> {
    try {
      await apiFetch(`/api/v1/profile/wishlists/${visibility}`, {
        method: 'DELETE',
      });
      return true;
    } catch {
      return false;
    }
  }

  async function updateWishlistTitle(
    visibility: WishlistVisibility,
    title: string
  ): Promise<UserWishlistSummary | null> {
    return await apiFetch<UserWishlistSummary>(`/api/v1/profile/wishlists/${visibility}`, {
      method: 'PATCH',
      body: { title },
    });
  }

  async function updateWishlistPrivacy(
    visibility: WishlistVisibility,
    isPublic: boolean
  ): Promise<UserWishlistSummary | null> {
    return await apiFetch<UserWishlistSummary>(`/api/v1/profile/wishlists/${visibility}/privacy`, {
      method: 'PATCH',
      body: { isPublic },
    });
  }

  async function getCloseFriends(): Promise<CloseFriendUser[]> {
    return await apiFetch<CloseFriendUser[]>('/api/v1/profile/wishlists/close-friends');
  }

  async function addCloseFriend(viewerId: string): Promise<CloseFriendUser> {
    return await apiFetch<CloseFriendUser>(
      `/api/v1/profile/wishlists/close-friends/${viewerId}`,
      {
        method: 'POST',
      }
    );
  }

  async function removeCloseFriend(viewerId: string): Promise<void> {
    await apiFetch(`/api/v1/profile/wishlists/close-friends/${viewerId}`, {
      method: 'DELETE',
    });
  }

  async function setReserve(
    userId: string,
    itemId: string | number,
    reserve: boolean,
    targetDate?: string
  ): Promise<ReserveMutationResult | null> {
    lastActionError.value = null;
    try {
      return await apiFetch<ReserveMutationResult>(
        `/api/v1/users/${userId}/wishlist/${itemId}/reserve`,
        {
          method: 'POST',
          body: targetDate ? { reserve, targetDate } : { reserve },
        }
      );
    } catch (err: unknown) {
      lastActionError.value = extractApiErrorMessage(
        err,
        'تغییر وضعیت رزرو انجام نشد.'
      );
      return null;
    }
  }

  async function setFavorite(
    userId: string,
    itemId: string | number,
    fav: boolean
  ): Promise<boolean> {
    try {
      await apiFetch(`/api/v1/users/${userId}/wishlist/${itemId}/favorite`, {
        method: 'POST',
        body: { fav },
      });
      return true;
    } catch {
      return false;
    }
  }

  async function previewLink(url: string): Promise<WishlistLinkPreview | null> {
    try {
      return await apiFetch<WishlistLinkPreview>('/api/v1/wishlist/preview-link', {
        method: 'POST',
        body: { url },
        timeout: 25_000,
      });
    } catch {
      return null;
    }
  }

  return {
    lastUploadError,
    lastActionError,
    uploadImage,
    previewLink,
    getWishlist,
    getItem,
    addItem,
    updateItem,
    deleteItem,
    deleteWishlist,
    updateWishlistTitle,
    updateWishlistPrivacy,
    getCloseFriends,
    addCloseFriend,
    removeCloseFriend,
    setReserve,
    setFavorite,
  };
}
