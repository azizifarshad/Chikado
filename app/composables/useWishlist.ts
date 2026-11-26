import type {
  CreateWishlistItemInput,
  WishlistData,
  WishlistEntry,
  WishlistItemDetailResponse,
} from '~~/shared/types';

export function useWishlist() {
  const config = useRuntimeConfig();
  const apiBase = config.public.apiBase;

  async function uploadImage(file: File): Promise<string | null> {
    try {
      const formData = new FormData();
      formData.append('file', file);
      const res = await $fetch<{ url: string }>(`${apiBase}/api/v1/wishlist/upload-image`, {
        method: 'POST',
        body: formData,
        credentials: 'include',
      });
      return res.url;
    } catch {
      return null;
    }
  }

  async function getWishlist(userId: string): Promise<WishlistData | null> {
    try {
      return await $fetch<WishlistData>(`${apiBase}/api/v1/users/${userId}/wishlist`, {
        credentials: 'include',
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
      return await $fetch<WishlistItemDetailResponse>(
        `${apiBase}/api/v1/users/${userId}/wishlist/${itemId}`,
        { credentials: 'include' }
      );
    } catch {
      return null;
    }
  }

  async function addItem(
    userId: string,
    item: CreateWishlistItemInput
  ): Promise<WishlistEntry | null> {
    try {
      return await $fetch<WishlistEntry>(`${apiBase}/api/v1/users/${userId}/wishlist`, {
        method: 'POST',
        body: item,
        credentials: 'include',
      });
    } catch {
      return null;
    }
  }

  async function setReserve(
    userId: string,
    itemId: string | number,
    reserve: boolean
  ): Promise<boolean> {
    try {
      await $fetch(`${apiBase}/api/v1/users/${userId}/wishlist/${itemId}/reserve`, {
        method: 'POST',
        body: { reserve },
        credentials: 'include',
      });
      return true;
    } catch {
      return false;
    }
  }

  async function setFavorite(
    userId: string,
    itemId: string | number,
    fav: boolean
  ): Promise<boolean> {
    try {
      await $fetch(`${apiBase}/api/v1/users/${userId}/wishlist/${itemId}/favorite`, {
        method: 'POST',
        body: { fav },
        credentials: 'include',
      });
      return true;
    } catch {
      return false;
    }
  }

  return { uploadImage, getWishlist, getItem, addItem, setReserve, setFavorite };
}
