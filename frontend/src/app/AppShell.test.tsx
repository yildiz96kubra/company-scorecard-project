import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { server } from '../test/server';
import { meSignedIn, testSession } from '../test/handlers';
import { renderApp } from '../test/renderApp';
import { AppShell } from './AppShell';

describe('AppShell', () => {
  it('AC1_shows_logo_six_disabled_menu_items_in_order_and_version', async () => {
    const user = userEvent.setup();
    const initialUrl = window.location.href;
    render(
      <AppShell title="Sistem durumu" session={testSession} onSignOut={() => Promise.resolve()}>
        <p>içerik</p>
      </AppShell>,
    );

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    expect(within(nav).getByText('ŞİRKET')).toBeInTheDocument();
    expect(within(nav).getByText('KARNESİ')).toBeInTheDocument();

    const items = within(nav).getAllByRole('button');
    expect(items.map((item) => item.textContent)).toEqual([
      'KarneYAKINDA',
      'Teklif HattıYAKINDA',
      'İşler ve GelirYAKINDA',
      'GiderlerYAKINDA',
      'HedeflerYAKINDA',
      'AyarlarYAKINDA',
    ]);
    for (const item of items) {
      expect(item).toHaveAttribute('aria-disabled', 'true');
    }

    // Etkisiz: tıklama ve klavye ile seçim sayfayı değiştirmez.
    const first = items[0];
    if (first === undefined) throw new Error('menü boş');
    await user.click(first);
    first.focus();
    await user.keyboard('{Enter}');
    await user.keyboard(' ');
    expect(window.location.href).toBe(initialUrl);
    expect(screen.getByText('içerik')).toBeInTheDocument();

    expect(within(nav).getByText(/Şirket Karnesi v0\.1\.0/)).toBeInTheDocument();
  });

  it('AC4_header_shows_name_org_role_and_sign_out', async () => {
    server.use(meSignedIn);
    renderApp('/durum');

    const header = await screen.findByRole('banner');
    expect(within(header).getByText('Ayşe Demir')).toBeInTheDocument();
    expect(within(header).getByText('Demir Mühendislik')).toBeInTheDocument();
    expect(within(header).getByText('SAHİP')).toBeInTheDocument();
    expect(within(header).getByRole('button', { name: 'Çıkış yap' })).toBeEnabled();
  });

  it('AC10_sign_out_goes_to_sign_in', async () => {
    let signOuts = 0;
    server.use(
      meSignedIn,
      http.post('/api/auth/sign-out', ({ request }) => {
        signOuts++;
        expect(request.headers.get('X-XSRF-TOKEN')).toBe('test-token');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { router } = renderApp('/durum');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Çıkış yap' }));

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/giris');
    });
    expect(signOuts).toBe(1);

    // Geri tuşu / eski adres korunan içeriği göstermez.
    await router.navigate('/durum');
    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/giris');
    });
    expect(screen.queryByRole('heading', { name: 'Sistem durumu' })).not.toBeInTheDocument();
  });
});
