import { Navigate, Outlet, useLocation, useSearchParams } from 'react-router';
import { tr } from '../i18n/tr';
import { useSession } from './SessionContext';

export const SIGN_IN_PATH = '/giris';
export const SIGN_UP_PATH = '/kayit';
export const HOME_PATH = '/durum';
export const RETURN_PARAM = 'donus';

/**
 * Dönüş adresi yalnız uygulama içi bir yol olabilir (açık yönlendirme yok): "/" ile başlar,
 * "//" ya da ters eğik çizgiyle başlamaz. Değilse açılış sayfası.
 */
export function safeReturnPath(value: string | null): string {
  const backslash = String.fromCharCode(92);
  if (
    value === null ||
    !value.startsWith('/') ||
    value.startsWith('//') ||
    value.startsWith('/' + backslash)
  ) {
    return HOME_PATH;
  }
  return value;
}

function Checking() {
  return (
    <div className="session-checking" role="status" aria-busy="true">
      {tr.sessionChecking}
    </div>
  );
}

/** Varsayılan ret (R10): oturumsuz her adres giriş ekranına gider ve girişten sonra oraya döner. */
export function RequireSession() {
  const { state } = useSession();
  const location = useLocation();
  if (state.status === 'loading') return <Checking />;
  if (state.status === 'signedOut') {
    const back = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`${SIGN_IN_PATH}?${RETURN_PARAM}=${back}`} replace />;
  }
  return <Outlet />;
}

/**
 * Oturumu açık kullanıcı giriş ve kayıt ekranlarında kalmaz (R10). Giriş başarılı olunca da
 * yönlendirme buradan yapılır: istenen adrese (dönüş parametresi) ya da açılış sayfasına.
 */
export function GuestOnly() {
  const { state } = useSession();
  const [params] = useSearchParams();
  if (state.status === 'loading') return <Checking />;
  if (state.status === 'signedIn') {
    return <Navigate to={safeReturnPath(params.get(RETURN_PARAM))} replace />;
  }
  return <Outlet />;
}
