import { useState } from 'react';
import type { ReactNode } from 'react';
import type { Session } from '../api/auth';
import { tr } from '../i18n/tr';
import { appVersion } from './appVersion';
import './AppShell.css';

/**
 * Uygulama kabuğu: kenar çubuğu (logo, menü, sürüm) + başlık çubuğu (spec 0001, R1–R2).
 * Başlıkta oturumdaki kullanıcının adı, kurumu, rolü ve "Çıkış yap" (spec 0002, R11).
 */
export function AppShell({
  title,
  session,
  onSignOut,
  children,
}: {
  title: string;
  session: Session;
  onSignOut: () => Promise<void>;
  children: ReactNode;
}) {
  const [signingOut, setSigningOut] = useState(false);
  const handleSignOut = () => {
    if (signingOut) return;
    setSigningOut(true);
    void onSignOut();
  };

  return (
    <div className="shell">
      <nav className="shell-nav" aria-label={tr.mainMenu}>
        <div className="shell-logo">
          {tr.appNamePrimary} <span className="shell-logo-accent">{tr.appNameAccent}</span>
        </div>
        <ul className="shell-menu">
          {tr.menu.map((label) => (
            <li key={label}>
              {/* Henüz yapılmamış ekran: odaklanabilir ama etkisiz; hiçbir yere gitmez (R2). */}
              <button type="button" className="shell-menu-item" aria-disabled="true">
                <span>{label}</span>
                <span className="shell-soon">{tr.comingSoon}</span>
              </button>
            </li>
          ))}
        </ul>
        <div className="shell-version">
          {tr.versionLine(appVersion)}
          <br />
          {tr.versionSubline}
        </div>
      </nav>
      <div className="shell-body">
        <header className="shell-header">
          <div className="shell-header-title">{title}</div>
          <div className="shell-header-user">
            <div className="shell-header-who">
              <div className="shell-header-name">{session.fullName}</div>
              <div className="shell-header-org">{session.organizationName}</div>
            </div>
            <span className="shell-role">{tr.roles[session.role]}</span>
            <button
              type="button"
              className="shell-sign-out"
              onClick={handleSignOut}
              disabled={signingOut}
              aria-busy={signingOut}
            >
              {tr.signOut}
            </button>
          </div>
        </header>
        {children}
      </div>
    </div>
  );
}
