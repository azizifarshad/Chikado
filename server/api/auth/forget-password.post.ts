import type { AuthResponse, ForgetPasswordInput } from '~~/shared/types';

export default defineEventHandler(async (event): Promise<AuthResponse> => {
  const body = await readBody<ForgetPasswordInput>(event);
  if (!body || !body.username) {
    throw createError({ statusCode: 400, statusMessage: 'شماره تلفن یا ایمیل الزامی است' });
  }

  return {
    success: true,
    message: 'کد بازیابی ارسال شد',
  };
});
