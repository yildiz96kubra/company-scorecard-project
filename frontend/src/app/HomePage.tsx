import { useNavigate } from 'react-router';
import { SystemStatusPage } from '../features/system-status/SystemStatusPage';
import { tr } from '../i18n/tr';
import { AppShell } from './AppShell';
import { SIGN_IN_PATH } from './RequireSession';
import { useSession } from './SessionContext';

/** Giriş sonrası açılış: kabuk + Sistem durumu; kayıttan gelinmişse hoş geldiniz notu (R11). */
export function HomePage() {
  const { state, signOut } = useSession();
  const navigate = useNavigate();
  if (state.status !== 'signedIn') return null;

  const handleSignOut = async () => {
    await signOut();
    await navigate(SIGN_IN_PATH, { replace: true });
  };

  return (
    <AppShell title={tr.status.title} session={state.session} onSignOut={handleSignOut}>
      {state.welcome && (
        <div className="shell-welcome" role="status">
          {tr.welcome(state.session.organizationName)}
        </div>
      )}
      <SystemStatusPage />
    </AppShell>
  );
}
