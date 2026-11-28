import type {
  CloseFriendUser,
  CreateWishlistItemInput,
  UpdateWishlistItemInput,
  UserWishlistSummary,
  WishlistData,
  WishlistEntry,
  WishlistItemDetailResponse,
  WishlistVisibility,
} from '~~/shared/types';

export function useWishlist() {
  async function uploadImage(file: File): Promise<string | null> {
    try {
      const formData = new FormData();
      formData.append('file', file);
      const res = await $fetch<{ url: string }>('/api/v1/wishlist/upload-image', {
        method: 'POST',
        body: formData,
        credentials: 'include',
      });
      return res.url;
    } catch {
      return null;
    }
  }

  async function getWishlist(
    userId: string,
    visibility?: WishlistVisibility
  ): Promise<WishlistData | null> {
    try {
      return await $fetch<WishlistData>(`/api/v1/users/${userId}/wishlist`, {
        query: visibility ? { visibility } : undefined,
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
        `/api/v1/users/${userId}/wishlist/${itemId}`,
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
      return await $fetch<WishlistEntry>(`/api/v1/users/${userId}/wishlist`, {
        method: 'POST',
        body: item,
        credentials: 'include',
      });
    } catch {
      return null;
    }
  }

  async function updateItem(
    itemId: string,
    item: UpdateWishlistItemInput
  ): Promise<WishlistEntry | null> {
    try {
      return await $fetch<WishlistEntry>(`/api/v1/wishlist/items/${itemId}`, {
        method: 'PATCH',
        body: item,
        credentials: 'include',
      });
    } catch {
      return null;
    }
  }

  async function deleteItem(itemId: string): Promise<boolean> {
    try {
      await $fetch(`/api/v1/wishlist/items/${itemId}`, {
        method: 'DELETE',
        credentials: 'include',
      });
      return true;
    } catch {
      return false;
    }
  }

  async function deleteWishlist(visibility: WishlistVisibility): Promise<boolean> {
    try {
      await $fetch(`/api/v1/profile/wishlists/${visibility}`, {
        method: 'DELETE',
        credentials: 'include',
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
    return await $fetch<UserWishlistSummary>(`/api/v1/profile/wishlists/${visibility}`, {
      method: 'PATCH',
      body: { title },
      credentials: 'include',
    });
  }

  async function getCloseFriends(): Promise<CloseFriendUser[]> {
    return await $fetch<CloseFriendUser[]>('/api/v1/profile/wishlists/close-friends', {
      credentials: 'include',
    });
  }

  async function addCloseFriend(viewerId: string): Promise<CloseFriendUser> {
    return await $fetch<CloseFriendUser>(
      `/api/v1/profile/wishlists/close-friends/${viewerId}`,
      {
        method: 'POST',
        credentials: 'include',
      }
    );
  }

  async function removeCloseFriend(viewerId: string): Promise<void> {
    await $fetch(`/api/v1/profile/wishlists/close-friends/${viewerId}`, {
      method: 'DELETE',
      credentials: 'include',
    });
  }

  async function setReserve(
    userId: string,
    itemId: string | number,
    reserve: boolean
  ): Promise<boolean> {
    try {
      await $fetch(`/api/v1/users/${userId}/wishlist/${itemId}/reserve`, {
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
      await $fetch(`/api/v1/users/${userId}/wishlist/${itemId}/favorite`, {
        method: 'POST',
        body: { fav },
        credentials: 'include',
      });
      return true;
    } catch {
      return false;
    }
  }

  return {
    uploadImage,
    getWishlist,
    getItem,
    addItem,
    updateItem,
    deleteItem,
    deleteWishlist,
    updateWishlistTitle,
    getCloseFriends,
    addCloseFriend,
    removeCloseFriend,
    setReserve,
    setFavorite,
  };
}
