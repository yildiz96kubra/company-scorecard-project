import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { getSession, signOut as apiSignOut } from '../api/auth';
import type { Session } from '../api/auth';

export type SessionState =
  | { status: 'loading' }
  | { status: 'signedOut' }
  | { status: 'signedIn'; session: Session; welcome: boolean };

type SessionApi = {
  state: SessionState;
  /** `welcome`: kayıttan gelindi, açılışta hoş geldiniz notu gösterilir (R11). */
  signedIn: (session: Session, welcome?: boolean) => void;
  signOut: () => Promise<void>;
};

const SessionContext = createContext<SessionApi | null>(null);

/** Oturum durumu (R10): açılışta `/api/auth/me` ile öğrenilir; giriş, kayıt ve çıkış günceller. */
export function SessionProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<SessionState>({ status: 'loading' });

  useEffect(() => {
    let active = true;
    void getSession().then((result) => {
      if (active) {
        setState(
          result.kind === 'signedIn'
            ? { status: 'signedIn', session: result.session, welcome: false }
            : { status: 'signedOut' },
        );
      }
    });
    return () => {
      active = false;
    };
  }, []);

  const signedIn = useCallback((session: Session, welcome = false) => {
    setState({ status: 'signedIn', session, welcome });
  }, []);

  const signOut = useCallback(async () => {
    await apiSignOut();
    setState({ status: 'signedOut' });
  }, []);

  const value = useMemo(() => ({ state, signedIn, signOut }), [state, signedIn, signOut]);
  return <SessionContext value={value}>{children}</SessionContext>;
}

export function useSession(): SessionApi {
  const value = useContext(SessionContext);
  if (value === null) {
    throw new Error('useSession yalnız SessionProvider içinde kullanılır.');
  }
  return value;
}
