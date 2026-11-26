import type { ProfileUser } from '~~/shared/types';

export function useUsers() {
  const config = useRuntimeConfig();
  const apiBase = config.public.apiBase;
  const auth = useAuth();

  const currentUserId = computed(() => auth.user.value?.id ?? '');

  async function getUser(id: string): Promise<ProfileUser | null> {
    try {
      return await $fetch<ProfileUser>(`${apiBase}/api/v1/users/${id}`, {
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
      return await $fetch<ProfileUser[]>(`${apiBase}/api/v1/users/search`, {
        query: { q: s },
        credentials: 'include',
      });
    } catch {
      return [];
    }
  }

  async function setFollow(
    id: string,
    follow: boolean
  ): Promise<{ isFollowing: boolean; isMutualFollow: boolean; followers: number } | null> {
    try {
      return await $fetch<{ isFollowing: boolean; isMutualFollow: boolean; followers: number }>(
        `${apiBase}/api/v1/users/${id}/follow`,
        {
          method: 'POST',
          body: { follow },
          credentials: 'include',
        }
      );
    } catch {
      return null;
    }
  }

  return { currentUserId, getUser, searchUsers, setFollow };
}
