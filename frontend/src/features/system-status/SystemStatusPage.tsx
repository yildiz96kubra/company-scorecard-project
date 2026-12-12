import { appVersion } from '../../app/appVersion';
import { tr } from '../../i18n/tr';
import { formatCheckedAt } from './formatCheckedAt';
import { useSystemStatus, type SystemStatus } from './useSystemStatus';
import './SystemStatusPage.css';

type Tone = 'green' | 'red' | 'gray';
type ValueTone = 'normal' | 'muted' | 'negative';

interface CardModel {
  title: string;
  pill: string;
  tone: Tone;
  value: string;
  valueTone: ValueTone;
  detail: string;
}

const t = tr.status;

const checkingCard = (title: string): CardModel => ({
  title,
  pill: t.pill.checking,
  tone: 'gray',
  value: t.value.pending,
  valueTone: 'muted',
  detail: t.detail.waiting,
});

const unreachableCard = (title: string, detail: string): CardModel => ({
  title,
  pill: t.pill.unreachable,
  tone: 'red',
  value: t.value.noResponse,
  valueTone: 'negative',
  detail,
});

function cardsFor(status: SystemStatus): CardModel[] {
  const app: CardModel = {
    title: t.cards.app,
    pill: t.pill.running,
    tone: 'green',
    value: t.value.version(appVersion),
    valueTone: 'normal',
    detail: t.detail.loadedInBrowser,
  };

  switch (status.phase) {
    case 'checking':
      return [app, checkingCard(t.cards.api), checkingCard(t.cards.database)];
    case 'apiDown':
      return [
        app,
        unreachableCard(t.cards.api, t.detail.apiUnreachable),
        {
          title: t.cards.database,
          pill: t.pill.unknown,
          tone: 'gray',
          value: t.value.unknown,
          valueTone: 'muted',
          detail: t.detail.databaseUnknown,
        },
      ];
    case 'connected':
    case 'databaseDown': {
      const api: CardModel = {
        title: t.cards.api,
        pill: t.pill.connected,
        tone: 'green',
        value: t.value.version(status.report.version),
        valueTone: 'normal',
        detail: t.detail.apiResponseTime(status.elapsedMs),
      };
      const major = status.report.database.majorVersion;
      const database: CardModel =
        status.phase === 'connected' && major !== null
          ? {
              title: t.cards.database,
              pill: t.pill.connected,
              tone: 'green',
              value: t.value.postgres(major),
              valueTone: 'normal',
              detail: t.detail.databaseConnected,
            }
          : unreachableCard(t.cards.database, t.detail.databaseUnreachable);
      return [app, api, database];
    }
  }
}

function ErrorAlert({
  title,
  body,
  onRetry,
}: {
  title: string;
  body: string;
  onRetry: () => void;
}) {
  return (
    <div role="alert" className="status-alert">
      <div>
        <div className="status-alert-title">{title}</div>
        <div className="status-alert-body">{body}</div>
      </div>
      <button type="button" className="status-retry" onClick={onRetry}>
        {t.retry}
      </button>
    </div>
  );
}

/** Açılış sayfası: uygulama, API ve veritabanı durumu (spec 0001, R3–R7, R10–R13). */
export function SystemStatusPage() {
  const { status, retry } = useSystemStatus();
  const checking = status.phase === 'checking';
  const checkedLine = checking
    ? t.checking
    : t.lastChecked(formatCheckedAt(status.checkedAt, new Date()));

  return (
    <main className="status-page">
      <div>
        <h1 className="status-title">{t.title}</h1>
        <p className="status-subtitle">
          {t.subtitle} · {checkedLine}
        </p>
      </div>

      {status.phase === 'apiDown' && (
        <ErrorAlert title={t.apiError.title} body={t.apiError.body} onRetry={retry} />
      )}
      {status.phase === 'databaseDown' && (
        <ErrorAlert title={t.databaseError.title} body={t.databaseError.body} onRetry={retry} />
      )}

      <div className="status-cards" aria-live="polite" aria-busy={checking}>
        {cardsFor(status).map((card) => (
          <section key={card.title} className="status-card" aria-label={card.title}>
            <div className="status-card-head">
              <h2 className="status-card-title">{card.title}</h2>
              <span className={`status-pill status-pill-${card.tone}`}>{card.pill}</span>
            </div>
            <div
              className={`status-card-value${card.valueTone === 'normal' ? '' : ` status-card-value-${card.valueTone}`}`}
            >
              {card.value}
            </div>
            <div className="status-card-detail">{card.detail}</div>
          </section>
        ))}
      </div>

      <section className="status-purpose">
        <h2 className="status-purpose-title">{t.purposeTitle}</h2>
        <p className="status-purpose-body">{t.purposeBody}</p>
      </section>
    </main>
  );
}
