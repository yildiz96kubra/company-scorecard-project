import { useCallback, useEffect, useState } from 'react';
import { getHealth, type HealthReport } from '../../api/client';

/** API 5 sn içinde yanıt vermezse "Sunucuya ulaşılamıyor" (spec 0001, R10). */
export const API_TIMEOUT_MS = 5000;

export type SystemStatus =
  | { phase: 'checking' }
  | { phase: 'connected'; report: HealthReport; elapsedMs: number; checkedAt: Date }
  | { phase: 'databaseDown'; report: HealthReport; elapsedMs: number; checkedAt: Date }
  | { phase: 'apiDown'; checkedAt: Date };

/**
 * Durumu yalnız sayfa açılışında ve `retry` ile denetler; periyodik yenileme yok (R13).
 * Her deneme 5 sn'lik bir AbortController ile sınırlıdır; hiçbir durumda "checking"de kalmaz.
 */
export function useSystemStatus(): { status: SystemStatus; retry: () => void } {
  const [status, setStatus] = useState<SystemStatus>({ phase: 'checking' });
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let disposed = false;
    const timer = setTimeout(() => {
      controller.abort();
    }, API_TIMEOUT_MS);

    void getHealth(controller.signal).then((result) => {
      clearTimeout(timer);
      if (disposed) {
        return;
      }
      const checkedAt = new Date();
      if (result.kind === 'unreachable') {
        setStatus({ phase: 'apiDown', checkedAt });
        return;
      }
      const phase = result.report.database.status === 'connected' ? 'connected' : 'databaseDown';
      setStatus({ phase, report: result.report, elapsedMs: result.elapsedMs, checkedAt });
    });

    return () => {
      disposed = true;
      clearTimeout(timer);
      controller.abort();
    };
  }, [attempt]);

  const retry = useCallback(() => {
    setStatus({ phase: 'checking' });
    setAttempt((n) => n + 1);
  }, []);

  return { status, retry };
}
