import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { AppShell } from './AppShell';

describe('AppShell', () => {
  it('AC1_shows_logo_six_disabled_menu_items_in_order_and_version', async () => {
    const user = userEvent.setup();
    const initialUrl = window.location.href;
    render(
      <AppShell title="Sistem durumu">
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
    expect(screen.getByText("Oturum açma bir sonraki spec'te")).toBeInTheDocument();
  });
});
