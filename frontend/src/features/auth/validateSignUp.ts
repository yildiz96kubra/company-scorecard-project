import type { FieldErrors, SignUpValues } from '../../api/auth';

/** Kayıt alanlarının istemci denetimi (R3). Kurallar ve kodlar backend'deki doğrulayıcıyla aynı. */
export const NAME_MAX = 100;
export const EMAIL_MAX = 254;
export const PASSWORD_MIN = 12;
export const PASSWORD_MAX = 128;
export const CURRENCIES = ['TRY', 'USD', 'EUR'] as const;

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validateSignUp(values: SignUpValues): FieldErrors {
  const errors: FieldErrors = {};
  for (const field of ['organizationName', 'fullName'] as const) {
    const value = values[field].trim();
    if (value.length === 0) errors[field] = 'required';
    else if (value.length > NAME_MAX) errors[field] = 'tooLong';
  }

  const email = values.email.trim();
  if (email.length === 0) errors.email = 'required';
  else if (email.length > EMAIL_MAX || !EMAIL_PATTERN.test(email)) errors.email = 'invalid';

  const password = values.password;
  if (password.length === 0) errors.password = 'required';
  else if (password.length < PASSWORD_MIN) errors.password = 'tooShort';
  else if (password.length > PASSWORD_MAX) errors.password = 'tooLong';

  if (!(CURRENCIES as readonly string[]).includes(values.currency)) errors.currency = 'invalid';
  return errors;
}
