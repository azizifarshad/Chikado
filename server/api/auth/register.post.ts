import type { AuthResponse, RegisterInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<AuthResponse> => {
  const body = await readBody<RegisterInput>(event);
  if (!body || !body.username) {
    throw createError({ statusCode: 400, statusMessage: 'نام کاربری الزامی است' });
  }

  return {
    success: true,
    message: 'ثبت‌نام با موفقیت انجام شد',
    token: `token_${Date.now()}`,
    userId: 'me',
  };
});
