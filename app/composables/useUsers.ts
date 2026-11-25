import type { ProfileUser } from '~~/shared/types';

const CURRENT_USER_ID = 'me';

export function useUsers() {
  async function getUser(id: string): Promise<ProfileUser | null> {
    try {
      const user = await $fetch<ProfileUser>(`/api/users/${id}`);
      return user;
    } catch {
      return null;
    }
  }

  async function searchUsers(q: string): Promise<ProfileUser[]> {
    const s = q.trim().toLowerCase().replace(/^@/, '');
    if (!s) return [];
    try {
      const users = await $fetch<ProfileUser[]>('/api/users/search', {
        query: { q: s },
      });
      return users;
    } catch {
      return [];
    }
  }

  async function setFollow(id: string, follow: boolean): Promise<{ isFollowing: boolean; followers: number } | null> {
    try {
      const res = await $fetch<{ isFollowing: boolean; followers: number }>(`/api/users/${id}/follow`, {
        method: 'POST',
      });
      return res;
    } catch {
      return null;
    }
  }

  return { currentUserId: CURRENT_USER_ID, getUser, searchUsers, setFollow };
}
