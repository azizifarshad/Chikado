import type {
  CreateWishlistItemInput,
  WishlistData,
  WishlistEntry,
  WishlistItemDetailResponse,
} from '~~/shared/types';

export function useWishlist() {
  async function getWishlist(userId: string): Promise<WishlistData | null> {
    try {
      const data = await $fetch<WishlistData>(`/api/users/${userId}/wishlist`);
      return data;
    } catch {
      return null;
    }
  }

  async function getItem(userId: string, itemId: number): Promise<WishlistItemDetailResponse | null> {
    try {
      const res = await $fetch<WishlistItemDetailResponse>(`/api/users/${userId}/wishlist/${itemId}`);
      return res;
    } catch {
      return null;
    }
  }

  async function addItem(userId: string, item: CreateWishlistItemInput): Promise<WishlistEntry | null> {
    try {
      const created = await $fetch<WishlistEntry>(`/api/users/${userId}/wishlist`, {
        method: 'POST',
        body: item,
      });
      return created;
    } catch {
      return null;
    }
  }

  async function setReserve(userId: string, itemId: number, reserve: boolean): Promise<boolean> {
    try {
      await $fetch(`/api/users/${userId}/wishlist/${itemId}/reserve`, {
        method: 'POST',
        body: { reserve },
      });
      return true;
    } catch {
      return false;
    }
  }

  async function setFavorite(userId: string, itemId: number, fav: boolean): Promise<boolean> {
    try {
      await $fetch(`/api/users/${userId}/wishlist/${itemId}/favorite`, {
        method: 'POST',
        body: { fav },
      });
      return true;
    } catch {
      return false;
    }
  }

  return { getWishlist, getItem, addItem, setReserve, setFavorite };
}
