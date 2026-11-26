import type { FollowRelationStatus, FollowUserItem, ProfileUser } from '~~/shared/types';

export interface FollowMutationResult {
  isFollowing: boolean;
  followStatus: FollowRelationStatus;
  incomingFollowStatus: FollowRelationStatus;
  isMutualFollow: boolean;
  followers: number;
  following: number;
}

export interface FollowActionResult {
  succeeded: boolean;
  message: string;
  followers: number;
  following: number;
  pendingFollowRequestsCount: number;
  isFollowing: boolean;
  followStatus: FollowRelationStatus;
  incomingFollowStatus: FollowRelationStatus;
  isMutualFollow: boolean;
}

export function useUsers() {
  const auth = useAuth();
  const currentUserId = computed(() => auth.user.value?.id ?? '');

  async function getUser(id: string): Promise<ProfileUser | null> {
    try {
      return await $fetch<ProfileUser>(`/api/v1/users/${id}`, {
        credentials: 'include',
      });
    } catch {
      return null;
    }
  }

  async function searchUsers(q: string): Promise<ProfileUser[]> {
    const s = q.trim().toLowerCase().replace(/^@/, '');
    if (!s) return [];
    try {
      return await $fetch<ProfileUser[]>('/api/v1/users/search', {
        query: { q: s },
        credentials: 'include',
      });
    } catch {
      return [];
    }
  }

  async function setFollow(id: string, follow: boolean): Promise<FollowMutationResult | null> {
    return await $fetch<FollowMutationResult>(`/api/v1/users/${id}/follow`, {
      method: 'POST',
      body: { follow },
      credentials: 'include',
    });
  }

  async function getFollowers(id: string): Promise<FollowUserItem[]> {
    return await $fetch<FollowUserItem[]>(`/api/v1/users/${id}/followers`, {
      credentials: 'include',
    });
  }

  async function getFollowing(id: string): Promise<FollowUserItem[]> {
    return await $fetch<FollowUserItem[]>(`/api/v1/users/${id}/following`, {
      credentials: 'include',
    });
  }

  async function getFollowRequests(): Promise<FollowUserItem[]> {
    return await $fetch<FollowUserItem[]>('/api/v1/profile/follow-requests', {
      credentials: 'include',
    });
  }

  async function acceptFollowRequest(followerId: string): Promise<FollowActionResult> {
    return await $fetch<FollowActionResult>(`/api/v1/profile/follow-requests/${followerId}/accept`, {
      method: 'POST',
      credentials: 'include',
    });
  }

  async function rejectFollowRequest(followerId: string): Promise<FollowActionResult> {
    return await $fetch<FollowActionResult>(`/api/v1/profile/follow-requests/${followerId}/reject`, {
      method: 'POST',
      credentials: 'include',
    });
  }

  async function removeFollower(followerId: string): Promise<FollowActionResult> {
    return await $fetch<FollowActionResult>(`/api/v1/profile/followers/${followerId}`, {
      method: 'DELETE',
      credentials: 'include',
    });
  }

  return {
    currentUserId,
    getUser,
    searchUsers,
    setFollow,
    getFollowers,
    getFollowing,
    getFollowRequests,
    acceptFollowRequest,
    rejectFollowRequest,
    removeFollower,
  };
}
