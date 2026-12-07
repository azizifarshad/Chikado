import type { UserGender } from './user';

export interface AdminUserSummary {
  id: string;
  username: string;
  name: string;
  phoneNumber: string;
  birthDate: string;
  gender: UserGender;
  bio: string | null;
  avatar: string;
  role: string;
  isPhoneVerified: boolean;
  createdAt: string;
  contactsCount: number;
  followersCount: number;
  followingCount: number;
}

export interface AdminUpdateUserPayload {
  name?: string;
  username?: string;
  phoneNumber?: string;
  birthDate?: string;
  gender?: UserGender;
  bio?: string;
  role?: 'User' | 'Admin';
  isPhoneVerified?: boolean;
  newPassword?: string;
}

export interface AdminContactItem {
  contactId: string;
  userId: string;
  savedName: string;
  name: string;
  username: string;
  phoneNumber: string;
  avatar: string;
  createdAt: string;
}

export interface AdminFollowUser {
  userId: string;
  name: string;
  username: string;
  phoneNumber: string;
  avatar: string;
  connectedAt: string;
}

export interface AdminUserRelations {
  userId: string;
  name: string;
  username: string;
  phoneNumber: string;
  avatar: string;
  contacts: AdminContactItem[];
  followers: AdminFollowUser[];
  following: AdminFollowUser[];
}
