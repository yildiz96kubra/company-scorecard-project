import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http, HttpResponse } from 'msw';
import { server } from '../../test/server';
import { testSession } from '../../test/handlers';
import { renderApp } from '../../test/renderApp';

const problem = (status: number, code: string) =>
  http.post('/api/auth/sign-in', () => HttpResponse.json({ status, code }, { status }));

async function fillAndSubmit(email = 'ayse@demir.com.tr', password = 'dogru-parola-uzun') {
  const user = userEvent.setup();
  await user.type(await screen.findByLabelText('E-posta'), email);
  await user.type(screen.getByLabelText('Parola'), password);
  await user.click(screen.getByRole('button', { name: 'Giriş yap' }));
  return user;
}

describe('SignInPage', () => {
  it('AC5_error_keeps_email_clears_password', async () => {
    server.use(problem(401, 'invalid_credentials'));
    renderApp('/giris');

    await fillAndSubmit();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('E-posta veya parola hatalı');
    expect(alert).toHaveTextContent('Bilgilerinizi kontrol edip tekrar deneyin.');
    expect(screen.getByLabelText('E-posta')).toHaveValue('ayse@demir.com.tr');
    expect(screen.getByLabelText('Parola')).toHaveValue('');
  });

  it('AC6_locked_alert', async () => {
    server.use(problem(423, 'locked_out'));
    renderApp('/giris');

    await fillAndSubmit();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Hesap geçici olarak kilitlendi');
    expect(alert).toHaveTextContent('15 dakika sonra tekrar deneyin.');
  });

  it('AC7_too_many_attempts_alert', async () => {
    server.use(problem(429, 'too_many_attempts'));
    renderApp('/giris');

    await fillAndSubmit();

    expect(await screen.findByRole('alert')).toHaveTextContent('Çok fazla deneme');
  });

  it('AC8_submitting_disables_form_single_request', async () => {
    let calls = 0;
    server.use(
      http.post('/api/auth/sign-in', async () => {
        calls++;
        await delay('infinite');
        return HttpResponse.json(testSession);
      }),
    );
    renderApp('/giris');

    const user = await fillAndSubmit();

    const button = await screen.findByRole('button', { name: 'Giriş yapılıyor…' });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute('aria-busy', 'true');
    expect(screen.getByLabelText('E-posta')).toBeDisabled();
    expect(screen.getByLabelText('Parola')).toBeDisabled();
    expect(screen.getByRole('checkbox', { name: 'Beni hatırla (14 gün)' })).toBeDisabled();
    await user.click(button);
    await user.keyboard('{Enter}');
    await waitFor(() => {
      expect(calls).toBe(1);
    });
  });

  it('AC16_labels_aria_invalid_alert_tab_order_enter_submits', async () => {
    let body: unknown = null;
    server.use(
      http.post('/api/auth/sign-in', async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ status: 401, code: 'invalid_credentials' }, { status: 401 });
      }),
    );
    renderApp('/giris');
    const user = userEvent.setup();
    const email = await screen.findByLabelText('E-posta');

    // Tab sırası görsel sıradır.
    await user.tab();
    expect(email).toHaveFocus();
    await user.tab();
    expect(screen.getByLabelText('Parola')).toHaveFocus();
    await user.tab();
    expect(screen.getByRole('checkbox', { name: 'Beni hatırla (14 gün)' })).toHaveFocus();
    await user.tab();
    expect(screen.getByRole('button', { name: 'Giriş yap' })).toHaveFocus();
    await user.tab();
    expect(screen.getByRole('link', { name: 'Kurum oluşturun' })).toHaveFocus();

    // Parola yöneticisiyle uyumlu alanlar; Enter formu gönderir.
    expect(email).toHaveAttribute('autocomplete', 'username');
    expect(screen.getByLabelText('Parola')).toHaveAttribute('autocomplete', 'current-password');
    await user.type(email, 'ayse@demir.com.tr');
    await user.type(screen.getByLabelText('Parola'), 'dogru-parola-uzun{Enter}');

    expect(await screen.findByRole('alert')).toHaveTextContent('E-posta veya parola hatalı');
    expect(body).toEqual({
      email: 'ayse@demir.com.tr',
      password: 'dogru-parola-uzun',
      rememberMe: false,
    });
  });
});
