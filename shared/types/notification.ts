import type { FollowRelationStatus } from './user';

export type NotificationType = 'event' | 'gift' | 'follow' | 'system';

export interface NotificationUser {
  id: string;
  name: string;
  username: string;
  avatar: string;
  isFollowing?: boolean;
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
}

export interface NotificationGift {
  id: string;
  title: string;
  image: string;
}

export interface NotificationItem {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  time: string;
  createdAt: string;
  isRead: boolean;
  user?: NotificationUser;
  gift?: NotificationGift;
  eventDate?: string;
  targetUrl?: string;
  reminderGroupKey?: string | null;
  isReminderMuted?: boolean;
  actionKind?: string | null;
  actionResponse?: 'yes' | 'no' | null;
}
