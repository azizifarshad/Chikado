import type { AdminUserRelations, AdminUserSummary } from '~~/shared/types';

export function useAdmin() {
  async function getUsers(): Promise<AdminUserSummary[]> {
    return await apiFetch<AdminUserSummary[]>('/api/v1/admin/users');
  }

  async function getUserRelations(userId: string): Promise<AdminUserRelations> {
    return await apiFetch<AdminUserRelations>(`/api/v1/admin/users/${userId}/relations`);
  }

  return {
    getUsers,
    getUserRelations,
  };
}
