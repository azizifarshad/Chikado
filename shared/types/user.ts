export type FollowRelationStatus = 'none' | 'pending' | 'accepted';
export type UserGender = 'male' | 'female' | 'prefer_not_to_say';
export type WishlistVisibility = 'followers' | 'close_friends';

export interface WishlistItem {
  id: string;
  image: string;
  alt: string;
  isReserved?: boolean;
}

export interface UserWishlistSummary {
  id: string;
  title: string;
  visibility: WishlistVisibility;
  itemCount: number;
  items: WishlistItem[];
  isPublic?: boolean;
}

export interface ReservedItem {
  id: string;
  image: string;
  alt: string;
  title: string;
  status: string;
  reserverAvatar: string;
  ownerId?: string;
  ownerName?: string;
  targetDate?: string | null;
}

export interface FollowUserItem {
  id: string;
  name: string;
  username: string;
  avatar: string;
  isFollowing: boolean;
  followStatus: FollowRelationStatus;
  incomingFollowStatus: FollowRelationStatus;
  isMutualFollow: boolean;
  requestedAt: string;
}

export interface ProfileUser {
  id: string;
  name: string;
  username: string;
  bio?: string;
  avatar: string;
  cover: string;
  birthDate?: string;
  gender?: UserGender;
  followers: number;
  following: number;
  isFollowing?: boolean;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
  isMutualFollow?: boolean;
  pendingFollowRequestsCount?: number;
  sentFollowRequestsCount?: number;
  mutualAvatars?: string[];
  wishlistCount: number;
  wishlist: WishlistItem[];
  wishlists?: UserWishlistSummary[];
  hasLockedWishlist?: boolean;
}

export interface HeaderUser {
  id: string;
  name: string;
  username: string;
  bio?: string;
  avatar: string;
  cover: string;
  birthDate?: string;
  gender?: UserGender;
  followers: number;
  following: number;
  isFollowing?: boolean;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
  isMutualFollow?: boolean;
  pendingFollowRequestsCount?: number;
  sentFollowRequestsCount?: number;
  mutualAvatars?: string[];
  hasLockedWishlist?: boolean;
}

export interface UserSummary {
  id: string;
  name: string;
  username: string;
  avatar: string;
  isFollowing?: boolean;
}

export interface ProfileResponse {
  user: ProfileUser;
  wishlist: WishlistItem[];
  wishlistCount: number;
  reserved: ReservedItem[];
  reservedCount: number;
}
