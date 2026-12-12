import { http, HttpResponse } from 'msw';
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

export const handlers = [healthOk];
