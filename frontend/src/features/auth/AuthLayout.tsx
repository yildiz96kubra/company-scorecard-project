import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { tr } from '../../i18n/tr';
import './auth.css';

export type AuthAlert = { title: string; body: string } | null;

/** Giriş ve kayıt ekranlarının ortak kartı (mockup 1797072112-8fac). */
export function AuthLayout({
  title,
  subtitle,
  alert,
  switchText,
  switchLink,
  switchTo,
  children,
}: {
  title: string;
  subtitle: string;
  alert: AuthAlert;
  switchText: string;
  switchLink: string;
  switchTo: string;
  children: ReactNode;
}) {
  return (
    <div className="auth-page">
      <div className="auth-column">
        <div className="auth-logo">
          {tr.appNamePrimary} <span className="auth-logo-accent">{tr.appNameAccent}</span>
        </div>
        <main className="auth-card">
          <div>
            <h1 className="auth-title">{title}</h1>
            <p className="auth-subtitle">{subtitle}</p>
          </div>
          {alert !== null && (
            <div className="auth-alert" role="alert">
              <div className="auth-alert-title">{alert.title}</div>
              <div className="auth-alert-body">{alert.body}</div>
            </div>
          )}
          {children}
          <p className="auth-switch">
            {switchText} <Link to={switchTo}>{switchLink}</Link>
          </p>
        </main>
        <p className="auth-note">{tr.auth.laterNote}</p>
      </div>
    </div>
  );
}

/** Etiketli alan: hata metni ve ipucu alana bağlıdır (aria-describedby), hata aria-invalid taşır. */
export function Field({
  id,
  label,
  error,
  hint,
  children,
}: {
  id: string;
  label: string;
  error: string | undefined;
  hint?: string;
  children: (describedBy: string | undefined, invalid: boolean) => ReactNode;
}) {
  const errorId = `${id}-error`;
  const hintId = `${id}-hint`;
  const describedBy =
    [error !== undefined ? errorId : null, hint !== undefined ? hintId : null]
      .filter((x) => x !== null)
      .join(' ') || undefined;
  return (
    <div className="auth-field">
      <label htmlFor={id} className="auth-label">
        {label}
      </label>
      {children(describedBy, error !== undefined)}
      {error !== undefined && (
        <div id={errorId} className="auth-field-error">
          {error}
        </div>
      )}
      {hint !== undefined && (
        <div id={hintId} className="auth-field-hint">
          {hint}
        </div>
      )}
    </div>
  );
}
