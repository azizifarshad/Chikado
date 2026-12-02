import type { FollowRelationStatus } from '~~/shared/types';

export interface FollowRelationLike {
  followStatus?: FollowRelationStatus;
  incomingFollowStatus?: FollowRelationStatus;
  isFollowing?: boolean;
  isMutualFollow?: boolean;
}

export type FollowDisplayState =
  | 'mutual'
  | 'following'
  | 'follow_back'
  | 'pending'
  | 'none';

export function resolveOutgoingFollowStatus(item: FollowRelationLike): FollowRelationStatus {
  if (item.followStatus) return item.followStatus;
  return item.isFollowing ? 'accepted' : 'none';
}

export function resolveFollowDisplayState(item: FollowRelationLike): FollowDisplayState {
  const outgoing = resolveOutgoingFollowStatus(item);
  if (outgoing === 'pending') return 'pending';
  if (outgoing === 'accepted') {
    const isMutual = item.isMutualFollow ?? item.incomingFollowStatus === 'accepted';
    return isMutual ? 'mutual' : 'following';
  }
  return item.incomingFollowStatus === 'accepted' ? 'follow_back' : 'none';
}

const FOLLOW_LABEL_MAP: Record<FollowDisplayState, string> = {
  mutual: 'دوست متقابل',
  following: 'دنبال می‌کنید',
  follow_back: 'متقابل دنبال کنید',
  pending: 'در انتظار تایید',
  none: 'دنبال کردن',
};

const FOLLOW_CLASS_MAP: Record<FollowDisplayState, string> = {
  mutual: 'border border-accent-300/80 bg-accent-100/80 text-accent-700 hover:bg-accent-100',
  following: 'border border-box-300 bg-box-secondary text-primary-500 hover:bg-box-tertiary',
  follow_back: 'bg-accent-500 text-white hover:bg-accent-600',
  pending: 'border border-accent-300 bg-accent-100/70 text-accent-700 hover:bg-accent-100',
  none: 'bg-accent-500 text-white hover:bg-accent-600',
};

export function getFollowStateLabel(item: FollowRelationLike): string {
  return FOLLOW_LABEL_MAP[resolveFollowDisplayState(item)];
}

export function getFollowStateClass(
  item: FollowRelationLike,
  variant: 'accent' | 'dark' = 'accent'
): string {
  const state = resolveFollowDisplayState(item);
  if (variant === 'dark' && (state === 'none' || state === 'follow_back')) {
    return 'bg-black text-white hover:bg-neutral-800';
  }
  return FOLLOW_CLASS_MAP[state];
}
