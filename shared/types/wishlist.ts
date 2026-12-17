import type { WishlistItem, WishlistVisibility } from './user';

export interface WishlistReserver {
  id: string;
  avatar: string;
}

export interface WishlistEntry {
  id: string;
  title: string;
  price: number;
  brand?: string;
  image: string;
  size?: string;
  colors?: string[];
  color?: string;
  shopUrl?: string;
  isReserved?: boolean;
  reservedBy?: WishlistReserver[];
  reservedByMe?: boolean;
  isFavorite?: boolean;
  reservationDate?: string | null;
}

export interface WishlistOwner {
  id: string;
  name: string;
  username: string;
  avatar: string;
}

export interface WishlistData {
  id: string;
  visibility: WishlistVisibility;
  owner: WishlistOwner;
  title: string;
  items: WishlistEntry[];
}

export interface WishlistItemDetailResponse {
  owner: WishlistOwner;
  item: WishlistEntry;
  visibility?: WishlistVisibility;
  wishlistTitle?: string;
}

export interface CreateWishlistItemInput {
  title: string;
  link?: string;
  note?: string;
  price?: number;
  image?: string;
  visibility?: WishlistVisibility;
}

export interface UpdateWishlistItemInput {
  title?: string;
  link?: string;
  note?: string;
  price?: number;
  image?: string;
  visibility?: WishlistVisibility;
}

export interface CloseFriendUser {
  id: string;
  name: string;
  username: string;
  avatar: string;
}
