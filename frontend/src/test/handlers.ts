import { http, HttpResponse } from 'msw';
import type { Session } from '../api/auth';
import type { HealthReport } from '../api/client';

/** Test sunucusunun gövdeleri, üretilen şema tiplerine uyar (Y6; plan 0001, sağlık sözleşmesi). */
export const healthyReport: HealthReport = {
  status: 'ok',
  version: '0.1.0',
  database: { status: 'connected', majorVersion: 18 },
};

export const degradedReport: HealthReport = {
  status: 'degraded',
  version: '0.1.0',
  database: { status: 'unreachable', majorVersion: null },
};

// Sözleşme: API çalıştığı sürece 200; durum gövdede (HealthEndpointTests aynı kodu doğrular).
export const healthOk = http.get('/api/health', () =>
  HttpResponse.json(healthyReport, { status: 200 }),
);
export const healthDegraded = http.get('/api/health', () =>
  HttpResponse.json(degradedReport, { status: 200 }),
);
export const healthNetworkError = http.get('/api/health', () => HttpResponse.error());
export const healthServerError = http.get(
  '/api/health',
  () => new HttpResponse(null, { status: 502 }),
);

/** Oturum (spec 0002): varsayılan oturumsuz; belirteç her zaman verilir. */
export const testSession: Session = {
  userId: '01980000-0000-7000-8000-000000000001',
  fullName: 'Ayşe Demir',
  organizationName: 'Demir Mühendislik',
  role: 'owner',
};
export const antiforgery = http.get('/api/auth/antiforgery', () =>
  HttpResponse.json({ token: 'test-token' }),
);
export const meSignedOut = http.get('/api/auth/me', () => new HttpResponse(null, { status: 401 }));
export const meSignedIn = http.get('/api/auth/me', () => HttpResponse.json(testSession));

export const handlers = [healthOk, antiforgery, meSignedOut];
