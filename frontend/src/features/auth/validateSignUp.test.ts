import type { SignUpValues } from '../../api/auth';
import { validateSignUp } from './validateSignUp';

const valid: SignUpValues = {
  organizationName: 'Demir Mühendislik',
  fullName: 'Ayşe Demir',
  email: 'ayse@demir.com.tr',
  password: 'a'.repeat(12),
  currency: 'TRY',
};

describe('validateSignUp', () => {
  it('AC2_valid_input_has_no_errors', () => {
    expect(validateSignUp(valid)).toEqual({});
  });

  it('AC2_name_boundaries_after_trim', () => {
    for (const [value, code] of [
      ['   ', 'required'],
      [' ' + 'a'.repeat(100) + ' ', undefined],
      ['a'.repeat(101), 'tooLong'],
      ['a', undefined],
    ] as const) {
      const errors = validateSignUp({ ...valid, organizationName: value, fullName: value });
      expect(errors.organizationName).toBe(code);
      expect(errors.fullName).toBe(code);
    }
  });

  it('AC2_email_format', () => {
    expect(validateSignUp({ ...valid, email: 'ayse@demir' }).email).toBe('invalid');
    expect(validateSignUp({ ...valid, email: 'ayse demir@x.com' }).email).toBe('invalid');
    expect(validateSignUp({ ...valid, email: '' }).email).toBe('required');
    expect(validateSignUp({ ...valid, email: '  ayse@demir.com.tr ' }).email).toBeUndefined();
  });

  it('AC2_password_boundaries_without_composition_rules', () => {
    expect(validateSignUp({ ...valid, password: 'a'.repeat(11) }).password).toBe('tooShort');
    expect(validateSignUp({ ...valid, password: 'a'.repeat(12) }).password).toBeUndefined();
    expect(validateSignUp({ ...valid, password: 'a'.repeat(128) }).password).toBeUndefined();
    expect(validateSignUp({ ...valid, password: 'a'.repeat(129) }).password).toBe('tooLong');
    expect(validateSignUp({ ...valid, password: '' }).password).toBe('required');
  });

  it('AC1_currency_is_one_of_three', () => {
    for (const currency of ['TRY', 'USD', 'EUR']) {
      expect(validateSignUp({ ...valid, currency }).currency).toBeUndefined();
    }
    expect(validateSignUp({ ...valid, currency: 'GBP' }).currency).toBe('invalid');
  });
});
