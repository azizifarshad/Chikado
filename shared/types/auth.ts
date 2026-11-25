export interface LoginInput {
  username: string;
  password?: string;
}

export interface RegisterInput {
  username: string;
  password?: string;
  confirmPassword?: string;
}

export interface ForgetPasswordInput {
  username: string;
}

export interface AuthResponse {
  success: boolean;
  message: string;
  token?: string;
  userId?: string;
}
