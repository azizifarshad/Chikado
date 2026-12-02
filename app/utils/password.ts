import { faNum } from '~/utils/format';

export const MIN_PASSWORD_LENGTH = 6;

/** Validates a password against the minimum length rule and returns a Persian error message if invalid. */
export function validatePassword(
  input: string,
  minLength = MIN_PASSWORD_LENGTH
): string | null {
  if (!input) {
    return 'گذرواژه الزامی است.';
  }
  if (!input.trim() || input.length < minLength) {
    return `گذرواژه حداقل باید ${faNum(minLength)} کاراکتر باشد.`;
  }
  return null;
}
