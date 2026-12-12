import type { components } from './schema';

/** Oturum sözleşmesinin tipleri yalnız üretilen şemadan gelir (Y6). */
export type Session = components['schemas']['SessionResponse'];
export type Role = components['schemas']['Role'];

export const signUpFields = [
  'organizationName',
  'fullName',
  'email',
  'password',
  'currency',
] as const;
export type SignUpField = (typeof signUpFields)[number];
export type SignUpValues = Record<SignUpField, string>;
export type FieldErrors = Partial<Record<SignUpField, string>>;

export type SessionResult = { kind: 'signedIn'; session: Session } | { kind: 'signedOut' };

export type SignInResult =
  | { kind: 'ok'; session: Session }
  | { kind: 'invalid' }
  | { kind: 'locked' }
  | { kind: 'tooMany' }
  | { kind: 'error' };

export type SignUpResult =
  | { kind: 'ok'; session: Session }
  | { kind: 'fieldErrors'; errors: FieldErrors }
  | { kind: 'emailTaken' }
  | { kind: 'tooMany' }
  | { kind: 'error' };

// CSRF belirteci oturum kimliğine bağlıdır: giriş, kayıt ve çıkıştan sonra yenisi alınır.
let antiforgeryToken: string | null = null;

const url = (path: string) => new URL(path, window.location.origin);

async function readJson(response: Response): Promise<unknown> {
  try {
    return (await response.json()) as unknown;
  } catch {
    return null;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function problemCode(body: unknown): string | null {
  return isRecord(body) && typeof body['code'] === 'string' ? body['code'] : null;
}

function isSession(value: unknown): value is Session {
  return (
    isRecord(value) &&
    typeof value['userId'] === 'string' &&
    typeof value['fullName'] === 'string' &&
    typeof value['organizationName'] === 'string' &&
    (value['role'] === 'owner' ||
      value['role'] === 'sales' ||
      value['role'] === 'finance' ||
      value['role'] === 'viewer')
  );
}

async function getAntiforgeryToken(): Promise<string> {
  if (antiforgeryToken !== null) {
    return antiforgeryToken;
  }
  const response = await fetch(url('/api/auth/antiforgery'), {
    credentials: 'same-origin',
    headers: { Accept: 'application/json' },
  });
  const body = await readJson(response);
  if (!response.ok || !isRecord(body) || typeof body['token'] !== 'string') {
    throw new Error('antiforgery');
  }
  antiforgeryToken = body['token'];
  return antiforgeryToken;
}

/** Güvensiz istek: CSRF başlığıyla; belirteç bayatsa bir kez yenileyip yeniden dener. */
async function post(path: string, body: unknown): Promise<{ response: Response; body: unknown }> {
  for (let attempt = 0; attempt < 2; attempt++) {
    const response = await fetch(url(path), {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
        'X-XSRF-TOKEN': await getAntiforgeryToken(),
      },
      body: JSON.stringify(body),
    });
    const parsed = await readJson(response);
    if (response.status === 400 && problemCode(parsed) === 'antiforgery' && attempt === 0) {
      antiforgeryToken = null;
      continue;
    }
    return { response, body: parsed };
  }
  throw new Error('unreachable');
}

/** `GET /api/auth/me`. 401 veya ulaşılamayan sunucu → oturum yok. */
export async function getSession(): Promise<SessionResult> {
  try {
    const response = await fetch(url('/api/auth/me'), {
      credentials: 'same-origin',
      headers: { Accept: 'application/json' },
    });
    const body = await readJson(response);
    return response.status === 200 && isSession(body)
      ? { kind: 'signedIn', session: body }
      : { kind: 'signedOut' };
  } catch {
    return { kind: 'signedOut' };
  }
}

export async function signIn(
  email: string,
  password: string,
  rememberMe: boolean,
): Promise<SignInResult> {
  try {
    const { response, body } = await post('/api/auth/sign-in', { email, password, rememberMe });
    if (response.status === 200 && isSession(body)) {
      antiforgeryToken = null;
      return { kind: 'ok', session: body };
    }
    if (response.status === 401) return { kind: 'invalid' };
    if (response.status === 423) return { kind: 'locked' };
    if (response.status === 429) return { kind: 'tooMany' };
    return { kind: 'error' };
  } catch {
    return { kind: 'error' };
  }
}

export async function signUp(values: SignUpValues): Promise<SignUpResult> {
  try {
    const { response, body } = await post('/api/auth/sign-up', values);
    if (response.status === 200 && isSession(body)) {
      antiforgeryToken = null;
      return { kind: 'ok', session: body };
    }
    if (response.status === 400 && isRecord(body) && isRecord(body['errors'])) {
      const raw = body['errors'];
      const errors: FieldErrors = {};
      for (const field of signUpFields) {
        const codes = raw[field];
        if (Array.isArray(codes) && typeof codes[0] === 'string') {
          errors[field] = codes[0];
        }
      }
      return { kind: 'fieldErrors', errors };
    }
    if (response.status === 409 && problemCode(body) === 'email_taken')
      return { kind: 'emailTaken' };
    if (response.status === 429) return { kind: 'tooMany' };
    return { kind: 'error' };
  } catch {
    return { kind: 'error' };
  }
}

/** Çıkış: yanıt ne olursa olsun yerel oturum biter. */
export async function signOut(): Promise<void> {
  try {
    await post('/api/auth/sign-out', {});
  } catch {
    // Sunucuya ulaşılamasa da kullanıcı giriş ekranına döner.
  } finally {
    antiforgeryToken = null;
  }
}

/** Yalnız testler için: modül durumunu sıfırlar. */
export function resetAuthClientForTests(): void {
  antiforgeryToken = null;
}
