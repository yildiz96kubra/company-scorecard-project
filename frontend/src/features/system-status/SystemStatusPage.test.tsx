import { act, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http, HttpResponse } from 'msw';
import { server } from '../../test/server';
import {
  healthDegraded,
  healthNetworkError,
  healthOk,
  healthServerError,
  healthyReport,
} from '../../test/handlers';
import { SystemStatusPage } from './SystemStatusPage';
import { API_TIMEOUT_MS } from './useSystemStatus';

const card = (name: string) => screen.getByRole('region', { name });
const cardArea = () => screen.getByText('UYGULAMA').closest('[aria-live]');

describe('SystemStatusPage', () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it('AC2_shows_checking_state_and_busy_region', async () => {
    server.use(
      http.get('/api/health', async () => {
        await delay('infinite');
        return HttpResponse.json(healthyReport);
      }),
    );
    render(<SystemStatusPage />);

    expect(within(card('API')).getByText('KONTROL EDİLİYOR')).toBeInTheDocument();
    expect(within(card('VERİTABANI')).getByText('KONTROL EDİLİYOR')).toBeInTheDocument();
    expect(cardArea()).toHaveAttribute('aria-busy', 'true');
    expect(cardArea()).toHaveAttribute('aria-live', 'polite');
    expect(screen.getByText(/kontrol ediliyor…/)).toBeInTheDocument();
    await act(async () => {
      await Promise.resolve();
    });
  });

  it('AC3_shows_connected_versions_and_checked_time', async () => {
    server.use(healthOk);
    render(<SystemStatusPage />);

    expect(await within(card('VERİTABANI')).findByText('PostgreSQL 18')).toBeInTheDocument();
    expect(within(card('UYGULAMA')).getByText('ÇALIŞIYOR')).toBeInTheDocument();
    expect(within(card('UYGULAMA')).getByText('v0.1.0')).toBeInTheDocument();
    expect(within(card('API')).getByText('BAĞLI')).toBeInTheDocument();
    expect(within(card('API')).getByText('v0.1.0')).toBeInTheDocument();
    expect(within(card('API')).getByText(/^Yanıt süresi \d+ ms$/)).toBeInTheDocument();
    expect(within(card('VERİTABANI')).getByText('BAĞLI')).toBeInTheDocument();
    expect(screen.getByText(/son kontrol: bugün \d{2}:\d{2}/)).toBeInTheDocument();
    expect(cardArea()).toHaveAttribute('aria-busy', 'false');
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('AC4_api_unreachable_and_timeout_show_alert_and_retry_restarts', async () => {
    const user = userEvent.setup();

    // 1) Ağ hatası.
    server.use(healthNetworkError);
    const { unmount } = render(<SystemStatusPage />);
    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText('Sunucuya ulaşılamıyor')).toBeInTheDocument();
    expect(within(card('API')).getByText('ULAŞILAMIYOR')).toBeInTheDocument();
    expect(within(card('VERİTABANI')).getByText('BİLİNMİYOR')).toBeInTheDocument();

    // 2) Tekrar dene kontrolü yeniden başlatır (AC-2 durumu) ve sonucu gösterir.
    let release: () => void = () => undefined;
    server.use(
      http.get('/api/health', async () => {
        await new Promise<void>((resolve) => {
          release = resolve;
        });
        return HttpResponse.json(healthyReport);
      }),
    );
    const retry = within(alert).getByRole('button', { name: 'Tekrar dene' });
    await user.click(retry);
    expect(within(card('API')).getByText('KONTROL EDİLİYOR')).toBeInTheDocument();
    expect(cardArea()).toHaveAttribute('aria-busy', 'true');
    release();
    expect(await within(card('VERİTABANI')).findByText('PostgreSQL 18')).toBeInTheDocument();
    unmount();

    // 3) Zaman aşımı (R10): API 5 sn içinde yanıt vermezse "Sunucuya ulaşılamıyor".
    // Sınır spec'in değeridir (R10: 5 sn), yalnız koddaki sabit değil.
    expect(API_TIMEOUT_MS).toBe(5000);
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] });
    server.use(
      http.get('/api/health', async () => {
        await delay('infinite');
        return HttpResponse.json(healthyReport);
      }),
    );
    render(<SystemStatusPage />);
    await act(async () => {
      await vi.advanceTimersByTimeAsync(API_TIMEOUT_MS - 1);
    });
    expect(within(card('API')).getByText('KONTROL EDİLİYOR')).toBeInTheDocument();
    await act(async () => {
      await vi.advanceTimersByTimeAsync(1);
    });
    vi.useRealTimers();
    expect(await screen.findByText('Sunucuya ulaşılamıyor')).toBeInTheDocument();
    expect(within(card('API')).getByText('ULAŞILAMIYOR')).toBeInTheDocument();
  });

  it('AC4_non_200_and_invalid_body_show_unreachable', async () => {
    server.use(healthServerError);
    const { unmount } = render(<SystemStatusPage />);
    expect(await screen.findByText('Sunucuya ulaşılamıyor')).toBeInTheDocument();
    unmount();

    server.use(http.get('/api/health', () => HttpResponse.json({ status: 'ok' })));
    render(<SystemStatusPage />);
    expect(await screen.findByText('Sunucuya ulaşılamıyor')).toBeInTheDocument();
  });

  it('AC5_database_unreachable_shows_alert', async () => {
    server.use(healthDegraded);
    render(<SystemStatusPage />);

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByText('Veritabanına ulaşılamıyor')).toBeInTheDocument();
    expect(within(alert).getByRole('button', { name: 'Tekrar dene' })).toBeInTheDocument();
    expect(within(card('API')).getByText('BAĞLI')).toBeInTheDocument();
    expect(within(card('VERİTABANI')).getByText('ULAŞILAMIYOR')).toBeInTheDocument();
  });

  it('AC6_ui_shows_no_technical_details', async () => {
    const leaky =
      'Npgsql.NpgsqlException: Host=db.internal;Port=5432;Password=s3cret at Program.Main() stack trace';
    const forbidden = [
      'Npgsql',
      'Exception',
      'Host=',
      'db.internal',
      '5432',
      's3cret',
      'stack',
      'localhost',
      '127.0.0.1',
    ];
    const scenarios = [
      http.get('/api/health', () => new HttpResponse(leaky, { status: 500 })),
      http.get('/api/health', () =>
        HttpResponse.json({ ...healthyReport, status: 'degraded', detail: leaky }, { status: 200 }),
      ),
      healthDegraded,
      healthNetworkError,
    ];

    for (const handler of scenarios) {
      server.use(handler);
      const { unmount } = render(<SystemStatusPage />);
      // Kontrol bitene kadar bekle (uyarılı ya da uyarısız sonuç).
      await waitFor(() => {
        expect(cardArea()).toHaveAttribute('aria-busy', 'false');
      });
      const text = document.body.textContent;
      for (const secret of forbidden) {
        expect(text).not.toContain(secret);
      }
      unmount();
    }
  });

  it('R13_no_periodic_refresh_single_fetch', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'setInterval', 'clearInterval'] });
    let calls = 0;
    server.use(
      http.get('/api/health', () => {
        calls += 1;
        return HttpResponse.json(healthyReport);
      }),
    );
    render(<SystemStatusPage />);

    await act(async () => {
      await vi.advanceTimersByTimeAsync(10 * 60 * 1000);
    });

    expect(calls).toBe(1);
    expect(within(card('VERİTABANI')).getByText('PostgreSQL 18')).toBeInTheDocument();
  });
});
