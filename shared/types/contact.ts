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
