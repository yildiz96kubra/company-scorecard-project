import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { server } from '../test/server';
import { meSignedIn, testSession } from '../test/handlers';
import { renderApp } from '../test/renderApp';
import { safeReturnPath } from './RequireSession';

const signInOk = http.post('/api/auth/sign-in', () => HttpResponse.json(testSession));

async function signInThroughForm() {
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText('E-posta'), 'ayse@demir.com.tr');
  await user.type(screen.getByLabelText('Parola'), 'dogru-parola-uzun');
  await user.click(screen.getByRole('button', { name: 'Giriş yap' }));
}

describe('RequireSession', () => {
  it('AC11_redirects_and_returns_to_requested_path', async () => {
    server.use(signInOk);
    const { router } = renderApp('/durum?sekme=api');

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/giris');
    });
    expect(router.state.location.search).toBe('?donus=%2Fdurum%3Fsekme%3Dapi');
    expect(screen.queryByRole('heading', { name: 'Sistem durumu' })).not.toBeInTheDocument();

    await signInThroughForm();

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/durum');
    });
    expect(router.state.location.search).toBe('?sekme=api');
    expect(await screen.findByRole('heading', { name: 'Sistem durumu' })).toBeInTheDocument();
  });

  it('AC11_rejects_external_return_url', async () => {
    const backslashPath = '/' + String.fromCharCode(92) + 'kotu.example';
    // URL ayrıştırıcı sekme/satır sonu karakterlerini siler: "/\t/kotu.example" → "//kotu.example".
    const controlPaths = [
      '/\t/kotu.example',
      '/\n/kotu.example',
      '/\r/kotu.example',
      '/durum\u0000',
    ];
    for (const unsafe of [
      null,
      'https://kotu.example',
      '//kotu.example',
      backslashPath,
      'durum',
      ...controlPaths,
    ]) {
      expect(safeReturnPath(unsafe)).toBe('/durum');
    }
    expect(safeReturnPath('/durum?sekme=api')).toBe('/durum?sekme=api');

    server.use(signInOk);
    const { router } = renderApp('/giris?donus=' + encodeURIComponent('//kotu.example/yol'));
    await signInThroughForm();

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/durum');
    });
  });

  it('AC11_signed_in_user_leaves_auth_pages', async () => {
    server.use(meSignedIn);
    for (const path of ['/giris', '/kayit']) {
      const { router, unmount } = renderApp(path);
      await waitFor(() => {
        expect(router.state.location.pathname).toBe('/durum');
      });
      expect(screen.queryByRole('button', { name: 'Giriş yap' })).not.toBeInTheDocument();
      unmount();
    }
  });
});
