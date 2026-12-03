import type { FollowRelationStatus } from './user';

export interface Contact {
  id: string;
  userId: string;
  name: string;
  username: string;
  avatar: string;
  isFollowing?: boolean;
  isMutualFollow?: boolean;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
}

export interface CreateContactInput {
  userId: string;
}

export interface UpdateContactInput {
  name: string;
}

export interface MatchPhoneEntryInput {
  name: string;
  phoneNumber: string;
}

export interface MatchedPhoneUser {
  userId: string;
  name: string;
  username: string;
  avatar: string;
  isFollowing?: boolean;
  isMutualFollow?: boolean;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
}

export interface MatchedPhoneContact {
  contactName: string;
  phoneNumber: string;
  normalizedPhone?: string | null;
  registeredUser?: MatchedPhoneUser | null;
}
