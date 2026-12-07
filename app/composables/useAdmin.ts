import type {
  AdminUpdateUserPayload,
  AdminUserRelations,
  AdminUserSummary,
} from '~~/shared/types';

export function useAdmin() {
  async function getUsers(): Promise<AdminUserSummary[]> {
    return await apiFetch<AdminUserSummary[]>('/api/v1/admin/users');
  }

  async function getUserRelations(userId: string): Promise<AdminUserRelations> {
    return await apiFetch<AdminUserRelations>(`/api/v1/admin/users/${userId}/relations`);
  }

  async function updateUser(
    userId: string,
    payload: AdminUpdateUserPayload,
  ): Promise<AdminUserSummary> {
    return await apiFetch<AdminUserSummary>(`/api/v1/admin/users/${userId}`, {
      method: 'PATCH',
      body: payload,
    });
  }

  async function deleteUser(userId: string): Promise<{ success: boolean; message: string }> {
    return await apiFetch<{ success: boolean; message: string }>(`/api/v1/admin/users/${userId}`, {
      method: 'DELETE',
    });
  }

  return {
    getUsers,
    getUserRelations,
    updateUser,
    deleteUser,
  };
}
