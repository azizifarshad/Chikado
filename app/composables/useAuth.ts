import type { UserGender } from '~~/shared/types';

export interface AuthUser {
  id: string;
  username: string;
  phoneNumber: string;
  name: string;
  avatar: string;
  birthDate: string;
  gender: UserGender;
  role: string;
  isPhoneVerified: boolean;
}

export interface AuthApiResponse {
  success: boolean;
  message: string;
  user?: AuthUser;
}

export function useAuth() {
  const user = useState<AuthUser | null>('auth_user', () => null);
  const checked = useState<boolean>('auth_checked', () => false);
  const isAuthenticated = computed(() => user.value !== null);

  async function fetchMe(): Promise<AuthUser | null> {
    try {
      const headers = import.meta.server ? useRequestHeaders(['cookie']) : undefined;
      const me = await $fetch<AuthUser>('/api/v1/auth/me', {
        credentials: 'include',
        headers,
      });
      user.value = me;
      checked.value = true;
      return me;
    } catch {
      user.value = null;
      checked.value = true;
      return null;
    }
  }

  async function register(payload: {
    username: string;
    phoneNumber: string;
    password: string;
    birthDate: string;
    gender?: UserGender;
    name?: string;
  }): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/register', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
  }

  async function verifyOtp(payload: {
    phoneNumber: string;
    code: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/verify-otp', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
    }
    return res;
  }

  async function sendOtp(phoneNumber: string, purpose: 0 | 1 | 2): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/send-otp', {
      method: 'POST',
      body: { phoneNumber, purpose },
      credentials: 'include',
    });
  }

  async function loginWithPassword(payload: {
    identifier: string;
    password: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/login', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
    }
    return res;
  }

  async function loginWithOtp(payload: {
    phoneNumber: string;
    code: string;
  }): Promise<AuthApiResponse> {
    const res = await $fetch<AuthApiResponse>('/api/v1/auth/login-otp', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
    if (res.success && res.user) {
      user.value = res.user;
      checked.value = true;
    }
    return res;
  }

  async function resetPassword(payload: {
    phoneNumber: string;
    code: string;
    newPassword: string;
  }): Promise<AuthApiResponse> {
    return await $fetch<AuthApiResponse>('/api/v1/auth/reset-password', {
      method: 'POST',
      body: payload,
      credentials: 'include',
    });
  }

  async function logout(): Promise<void> {
    try {
      await $fetch('/api/v1/auth/logout', {
        method: 'POST',
        credentials: 'include',
      });
    } finally {
      user.value = null;
      checked.value = true;
      useState<unknown[]>('notifications_list', () => []).value = [];
      useState<boolean>('notifications_loaded', () => false).value = false;
      useState<boolean>('notifications_fetching', () => false).value = false;
      useState<number>('notifications_last_fetched', () => 0).value = 0;
      useState<unknown[]>('contacts_list', () => []).value = [];
      useState<boolean>('contacts_loaded', () => false).value = false;
    }
  }

  return {
    user,
    checked,
    isAuthenticated,
    fetchMe,
    register,
    verifyOtp,
    sendOtp,
    loginWithPassword,
    loginWithOtp,
    resetPassword,
    logout,
  };
}
