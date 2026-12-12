import type { ReactNode } from 'react';
import { tr } from '../i18n/tr';
import { appVersion } from './appVersion';
import './AppShell.css';

/** Uygulama kabuğu: kenar çubuğu (logo, menü, sürüm) + başlık çubuğu (spec 0001, R1–R2). */
export function AppShell({ title, children }: { title: string; children: ReactNode }) {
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
          <div className="shell-header-user">{tr.signInLater}</div>
        </header>
        {children}
      </div>
    </div>
  );
}
