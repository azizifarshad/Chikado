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
      return await apiFetch<ProfileUser>(`/api/v1/users/${id}`);
    } catch {
      return null;
    }
  }

  async function searchUsers(q: string): Promise<ProfileUser[]> {
    const s = q.trim().toLowerCase().replace(/^@/, '');
    if (!s) return [];
    try {
      return await apiFetch<ProfileUser[]>('/api/v1/users/search', {
        query: { q: s },
      });
    } catch {
      return [];
    }
  }

  async function setFollow(id: string, follow: boolean): Promise<FollowMutationResult | null> {
    return await apiFetch<FollowMutationResult>(`/api/v1/users/${id}/follow`, {
      method: 'POST',
      body: { follow },
    });
  }

  async function getFollowers(id: string): Promise<FollowUserItem[]> {
    return await apiFetch<FollowUserItem[]>(`/api/v1/users/${id}/followers`);
  }

  async function getFollowing(id: string): Promise<FollowUserItem[]> {
    return await apiFetch<FollowUserItem[]>(`/api/v1/users/${id}/following`);
  }

  async function getFollowRequests(): Promise<FollowUserItem[]> {
    return await apiFetch<FollowUserItem[]>('/api/v1/profile/follow-requests');
  }

  async function getSentFollowRequests(): Promise<FollowUserItem[]> {
    return await apiFetch<FollowUserItem[]>('/api/v1/profile/follow-requests/sent');
  }

  async function acceptFollowRequest(followerId: string): Promise<FollowActionResult> {
    return await apiFetch<FollowActionResult>(`/api/v1/profile/follow-requests/${followerId}/accept`, {
      method: 'POST',
    });
  }

  async function rejectFollowRequest(followerId: string): Promise<FollowActionResult> {
    return await apiFetch<FollowActionResult>(`/api/v1/profile/follow-requests/${followerId}/reject`, {
      method: 'POST',
    });
  }

  async function removeFollower(followerId: string): Promise<FollowActionResult> {
    return await apiFetch<FollowActionResult>(`/api/v1/profile/followers/${followerId}`, {
      method: 'DELETE',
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
    getSentFollowRequests,
    acceptFollowRequest,
    rejectFollowRequest,
    removeFollower,
  };
}
