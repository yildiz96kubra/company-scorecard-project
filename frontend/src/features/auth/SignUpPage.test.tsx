import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { delay, http, HttpResponse } from 'msw';
import { server } from '../../test/server';
import { testSession } from '../../test/handlers';
import { renderApp } from '../../test/renderApp';

type Values = { org: string; name: string; email: string; password: string };
const validValues: Values = {
  org: 'Demir Mühendislik',
  name: 'Ayşe Demir',
  email: 'ayse@demir.com.tr',
  password: 'uzun-bir-parola-cümlesi',
};

async function fill(values: Partial<Values> = {}) {
  const v = { ...validValues, ...values };
  const user = userEvent.setup();
  const type = async (label: string, value: string) => {
    if (value !== '') await user.type(screen.getByLabelText(label), value);
  };
  await screen.findByLabelText('Kurum adı');
  await type('Kurum adı', v.org);
  await type('Ad soyad', v.name);
  await type('E-posta', v.email);
  await type('Parola', v.password);
  return user;
}

describe('SignUpPage', () => {
  it('AC1_successful_sign_up_lands_on_status_with_welcome', async () => {
    let body: unknown = null;
    server.use(
      http.post('/api/auth/sign-up', async ({ request }) => {
        body = await request.json();
        return HttpResponse.json(testSession);
      }),
    );
    const { router } = renderApp('/kayit');

    const user = await fill();
    expect(screen.getByLabelText('Para birimi')).toHaveValue('TRY');
    await user.selectOptions(screen.getByLabelText('Para birimi'), 'USD');
    await user.click(screen.getByRole('button', { name: 'Kurumu oluştur' }));

    expect(
      await screen.findByText(
        'Hoş geldiniz. Demir Mühendislik kurumu oluşturuldu; bu alanda yalnız kurumunuzun verisi görünür.',
      ),
    ).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/durum');
    expect(screen.getByRole('heading', { name: 'Sistem durumu' })).toBeInTheDocument();
    expect(body).toEqual({
      organizationName: 'Demir Mühendislik',
      fullName: 'Ayşe Demir',
      email: 'ayse@demir.com.tr',
      password: 'uzun-bir-parola-cümlesi',
      currency: 'USD',
    });
  });

  it('AC2_field_errors_keep_values_except_password', async () => {
    let calls = 0;
    server.use(
      http.post('/api/auth/sign-up', () => {
        calls++;
        return HttpResponse.json({ errors: { fullName: ['tooLong'] } }, { status: 400 });
      }),
    );
    renderApp('/kayit');

    // İstemci denetimi: istek gitmez.
    const user = await fill({ org: '', email: 'ayse@demir', password: 'kisa' });
    await user.click(screen.getByRole('button', { name: 'Kurumu oluştur' }));

    expect(await screen.findByText('Kurum adı gerekli.')).toBeInTheDocument();
    expect(screen.getByText('Geçerli bir e-posta adresi girin.')).toBeInTheDocument();
    expect(screen.getByText('Parola en az 12 karakter olmalı.')).toBeInTheDocument();
    expect(screen.getByLabelText('Kurum adı')).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText('E-posta')).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText('Ad soyad')).toHaveAttribute('aria-invalid', 'false');
    expect(screen.getByLabelText('Ad soyad')).toHaveValue('Ayşe Demir');
    expect(screen.getByLabelText('E-posta')).toHaveValue('ayse@demir');
    expect(screen.getByLabelText('Parola')).toHaveValue('');
    expect(calls).toBe(0);

    // Sunucunun alan hatası da aynı yerde görünür.
    await user.type(screen.getByLabelText('Kurum adı'), 'Demir Mühendislik');
    await user.clear(screen.getByLabelText('E-posta'));
    await user.type(screen.getByLabelText('E-posta'), 'ayse@demir.com.tr');
    await user.type(screen.getByLabelText('Parola'), 'uzun-bir-parola-cümlesi');
    await user.click(screen.getByRole('button', { name: 'Kurumu oluştur' }));

    expect(await screen.findByText('Ad soyad en fazla 100 karakter olabilir.')).toBeInTheDocument();
    expect(screen.getByLabelText('Ad soyad')).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText('Kurum adı')).toHaveValue('Demir Mühendislik');
    expect(screen.getByLabelText('Parola')).toHaveValue('');
    expect(calls).toBe(1);
  });

  it('AC3_email_taken_alert', async () => {
    server.use(
      http.post('/api/auth/sign-up', () =>
        HttpResponse.json({ status: 409, code: 'email_taken' }, { status: 409 }),
      ),
    );
    renderApp('/kayit');

    const user = await fill();
    await user.click(screen.getByRole('button', { name: 'Kurumu oluştur' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Bu e-posta ile bir hesap var');
    expect(alert).toHaveTextContent('Giriş yapmayı deneyin.');
    expect(screen.getByLabelText('E-posta')).toHaveValue('ayse@demir.com.tr');
  });

  it('AC8_submitting_disables_form_single_request', async () => {
    let calls = 0;
    server.use(
      http.post('/api/auth/sign-up', async () => {
        calls++;
        await delay('infinite');
        return HttpResponse.json(testSession);
      }),
    );
    renderApp('/kayit');

    const user = await fill();
    await user.click(screen.getByRole('button', { name: 'Kurumu oluştur' }));

    const button = await screen.findByRole('button', { name: 'Kurum oluşturuluyor…' });
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute('aria-busy', 'true');
    for (const label of ['Kurum adı', 'Ad soyad', 'E-posta', 'Parola', 'Para birimi']) {
      expect(screen.getByLabelText(label)).toBeDisabled();
    }
    await user.click(button);
    await waitFor(() => {
      expect(calls).toBe(1);
    });
  });

  it('AC16_labels_aria_invalid_alert_tab_order_enter_submits', async () => {
    renderApp('/kayit');
    const user = userEvent.setup();
    await screen.findByLabelText('Kurum adı');

    const order = ['Kurum adı', 'Ad soyad', 'E-posta', 'Parola', 'Para birimi'];
    for (const label of order) {
      await user.tab();
      expect(screen.getByLabelText(label)).toHaveFocus();
    }
    await user.tab();
    expect(screen.getByRole('button', { name: 'Kurumu oluştur' })).toHaveFocus();
    await user.tab();
    expect(screen.getByRole('link', { name: 'Giriş yapın' })).toHaveFocus();

    // İpucu alana bağlı; Enter gönderir; hata metni alana bağlanır.
    const password = screen.getByLabelText('Parola');
    expect(password).toHaveAccessibleDescription(
      'En az 12 karakter. Uzun bir cümle iyi bir paroladır.',
    );
    expect(password).toHaveAttribute('autocomplete', 'new-password');
    await user.type(password, 'kisa{Enter}');

    expect(await screen.findByText('Parola en az 12 karakter olmalı.')).toBeInTheDocument();
    expect(password).toHaveAttribute('aria-invalid', 'true');
    expect(password).toHaveAccessibleDescription(
      'Parola en az 12 karakter olmalı. En az 12 karakter. Uzun bir cümle iyi bir paroladır.',
    );
    expect(screen.getByLabelText('Kurum adı')).toHaveAccessibleDescription('Kurum adı gerekli.');
    expect(within(screen.getByRole('main')).queryByRole('alert')).not.toBeInTheDocument();
  });
});
