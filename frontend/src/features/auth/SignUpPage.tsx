import { useRef, useState } from 'react';
import type { SubmitEvent } from 'react';
import { signUp } from '../../api/auth';
import type { FieldErrors, SignUpField, SignUpValues } from '../../api/auth';
import { SIGN_IN_PATH } from '../../app/RequireSession';
import { useSession } from '../../app/SessionContext';
import { tr } from '../../i18n/tr';
import { AuthLayout, Field } from './AuthLayout';
import type { AuthAlert } from './AuthLayout';
import { CURRENCIES, validateSignUp } from './validateSignUp';

const alerts = tr.auth.alerts;

/** Hata kodu → alanın Türkçe mesajı (kodlar backend'le ortak). */
function message(field: SignUpField, code: string | undefined): string | undefined {
  if (code === undefined) return undefined;
  const texts: Partial<Record<string, string>> = tr.auth.fieldErrors[field];
  return texts[code] ?? tr.auth.fieldErrors.fallback;
}

/** Kayıt (R1–R4): kurum + sahibi; hatalı alanlar ayrı ayrı, girilen değerler (parola hariç) korunur. */
export function SignUpPage() {
  const [values, setValues] = useState<SignUpValues>({
    organizationName: '',
    fullName: '',
    email: '',
    password: '',
    currency: 'TRY',
  });
  const [errors, setErrors] = useState<FieldErrors>({});
  const [busy, setBusy] = useState(false);
  const [alert, setAlert] = useState<AuthAlert>(null);
  const inFlight = useRef(false);
  const { signedIn } = useSession();

  const set = (field: SignUpField) => (value: string) => {
    setValues((v) => ({ ...v, [field]: value }));
  };

  const submit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (inFlight.current) return;
    setAlert(null);
    const local = validateSignUp(values);
    if (Object.keys(local).length > 0) {
      setErrors(local);
      setValues((v) => ({ ...v, password: '' }));
      return;
    }
    inFlight.current = true;
    setBusy(true);
    setErrors({});
    const result = await signUp({
      ...values,
      organizationName: values.organizationName.trim(),
      fullName: values.fullName.trim(),
      email: values.email.trim(),
    });
    inFlight.current = false;
    setBusy(false);
    if (result.kind === 'ok') {
      signedIn(result.session, true);
      return;
    }
    setValues((v) => ({ ...v, password: '' }));
    if (result.kind === 'fieldErrors') setErrors(result.errors);
    else if (result.kind === 'emailTaken') setAlert(alerts.emailTaken);
    else if (result.kind === 'tooMany') setAlert(alerts.tooMany);
    else setAlert(alerts.error);
  };

  const t = tr.auth.signUp;
  const text = (
    field: Exclude<SignUpField, 'currency'>,
    label: string,
    type: string,
    autoComplete: string,
    extra: { placeholder?: string; hint?: string } = {},
  ) => (
    <Field
      id={`sign-up-${field}`}
      label={label}
      error={message(field, errors[field])}
      {...(extra.hint !== undefined ? { hint: extra.hint } : {})}
    >
      {(describedBy, invalid) => (
        <input
          id={`sign-up-${field}`}
          className="auth-input"
          type={type}
          autoComplete={autoComplete}
          placeholder={extra.placeholder}
          value={values[field]}
          disabled={busy}
          aria-invalid={invalid}
          aria-describedby={describedBy}
          onChange={(e) => {
            set(field)(e.target.value);
          }}
        />
      )}
    </Field>
  );

  return (
    <AuthLayout
      title={t.title}
      subtitle={t.subtitle}
      alert={alert}
      switchText={t.switchText}
      switchLink={t.switchLink}
      switchTo={SIGN_IN_PATH}
    >
      <form className="auth-form" noValidate onSubmit={(e) => void submit(e)}>
        {text('organizationName', t.organizationName, 'text', 'organization', {
          placeholder: t.organizationPlaceholder,
        })}
        {text('fullName', t.fullName, 'text', 'name')}
        {text('email', t.email, 'email', 'email', { placeholder: tr.auth.emailPlaceholder })}
        {text('password', t.password, 'password', 'new-password', { hint: t.passwordHint })}
        <Field
          id="sign-up-currency"
          label={t.currency}
          error={message('currency', errors.currency)}
          hint={t.currencyHint}
        >
          {(describedBy, invalid) => (
            <select
              id="sign-up-currency"
              className="auth-input"
              value={values.currency}
              disabled={busy}
              aria-invalid={invalid}
              aria-describedby={describedBy}
              onChange={(e) => {
                set('currency')(e.target.value);
              }}
            >
              {CURRENCIES.map((code) => (
                <option key={code} value={code}>
                  {t.currencies[code]}
                </option>
              ))}
            </select>
          )}
        </Field>
        <button type="submit" className="auth-submit" disabled={busy} aria-busy={busy}>
          {busy ? t.submitting : t.submit}
        </button>
      </form>
    </AuthLayout>
  );
}
