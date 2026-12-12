import { useRef, useState } from 'react';
import type { SubmitEvent } from 'react';
import { signIn } from '../../api/auth';
import { SIGN_UP_PATH } from '../../app/RequireSession';
import { useSession } from '../../app/SessionContext';
import { tr } from '../../i18n/tr';
import { AuthLayout, Field } from './AuthLayout';
import type { AuthAlert } from './AuthLayout';

const alerts = tr.auth.alerts;

/** Giriş (R6–R9): hatalı bilgi, kilit ve deneme sınırı ayrı uyarılarla; e-posta korunur. */
export function SignInPage() {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(false);
  const [busy, setBusy] = useState(false);
  const [alert, setAlert] = useState<AuthAlert>(null);
  const inFlight = useRef(false);
  const { signedIn } = useSession();

  const submit = async (event: SubmitEvent<HTMLFormElement>) => {
    event.preventDefault();
    // Çift gönderim tek istek (AC-8).
    if (inFlight.current) return;
    inFlight.current = true;
    setBusy(true);
    setAlert(null);
    const result = await signIn(email.trim(), password, rememberMe);
    inFlight.current = false;
    setBusy(false);
    if (result.kind === 'ok') {
      // Yönlendirme GuestOnly'de: istenen adrese döner (R10).
      signedIn(result.session);
      return;
    }
    setPassword('');
    setAlert(
      result.kind === 'invalid'
        ? alerts.invalid
        : result.kind === 'locked'
          ? alerts.locked
          : result.kind === 'tooMany'
            ? alerts.tooMany
            : alerts.error,
    );
  };

  const t = tr.auth.signIn;
  return (
    <AuthLayout
      title={t.title}
      subtitle={t.subtitle}
      alert={alert}
      switchText={t.switchText}
      switchLink={t.switchLink}
      switchTo={SIGN_UP_PATH}
    >
      <form className="auth-form" noValidate onSubmit={(e) => void submit(e)}>
        <Field id="sign-in-email" label={t.email} error={undefined}>
          {(describedBy) => (
            <input
              id="sign-in-email"
              className="auth-input"
              type="email"
              autoComplete="username"
              placeholder={tr.auth.emailPlaceholder}
              value={email}
              disabled={busy}
              aria-describedby={describedBy}
              onChange={(e) => {
                setEmail(e.target.value);
              }}
            />
          )}
        </Field>
        <Field id="sign-in-password" label={t.password} error={undefined}>
          {(describedBy) => (
            <input
              id="sign-in-password"
              className="auth-input"
              type="password"
              autoComplete="current-password"
              value={password}
              disabled={busy}
              aria-describedby={describedBy}
              onChange={(e) => {
                setPassword(e.target.value);
              }}
            />
          )}
        </Field>
        <label className="auth-remember">
          <input
            type="checkbox"
            checked={rememberMe}
            disabled={busy}
            onChange={(e) => {
              setRememberMe(e.target.checked);
            }}
          />
          {t.rememberMe}
        </label>
        <button type="submit" className="auth-submit" disabled={busy} aria-busy={busy}>
          {busy ? t.submitting : t.submit}
        </button>
      </form>
    </AuthLayout>
  );
}
