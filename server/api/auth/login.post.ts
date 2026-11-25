import type { AuthResponse, LoginInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<AuthResponse> => {
  const body = await readBody<LoginInput>(event);
  if (!body || !body.username) {
    throw createError({ statusCode: 400, statusMessage: 'نام کاربری الزامی است' });
  }

  // Simulated authentication
  return {
    success: true,
    message: 'ورود با موفقیت انجام شد',
    token: `token_${Date.now()}`,
    userId: 'me',
  };
});
