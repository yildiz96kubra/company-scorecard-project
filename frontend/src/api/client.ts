import type { components } from './schema';

/** API sözleşmesinin tipleri yalnız üretilen şemadan gelir (Y6). */
export type HealthReport = components['schemas']['HealthReport'];

export type HealthResult =
  { kind: 'reachable'; report: HealthReport; elapsedMs: number } | { kind: 'unreachable' };

const unreachable: HealthResult = { kind: 'unreachable' };

/**
 * `GET /api/health`. Eşleme (plan 0001, sağlık sözleşmesi): 200 + şemaya uyan gövde → gövdedeki
 * durum; ağ hatası, iptal/zaman aşımı, 200 dışı her kod veya şemaya uymayan gövde → ulaşılamıyor.
 * Hata ayrıntısı dışarı taşınmaz (R7).
 */
export async function getHealth(signal: AbortSignal): Promise<HealthResult> {
  const started = performance.now();
  try {
    const response = await fetch(new URL('/api/health', window.location.origin), {
      signal,
      headers: { Accept: 'application/json' },
    });
    if (response.status !== 200) {
      return unreachable;
    }
    const body: unknown = await response.json();
    if (!isHealthReport(body)) {
      return unreachable;
    }
    return { kind: 'reachable', report: body, elapsedMs: Math.round(performance.now() - started) };
  } catch {
    return unreachable;
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

export function isHealthReport(value: unknown): value is HealthReport {
  if (!isRecord(value) || !isRecord(value['database'])) {
    return false;
  }
  const database = value['database'];
  const major = database['majorVersion'];
  return (
    (value['status'] === 'ok' || value['status'] === 'degraded') &&
    typeof value['version'] === 'string' &&
    (database['status'] === 'connected' || database['status'] === 'unreachable') &&
    (major === null || (typeof major === 'number' && Number.isInteger(major)))
  );
}
