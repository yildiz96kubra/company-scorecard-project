import { tr } from '../../i18n/tr';

/** V4 varsayılanı: henüz kurum yok, saat dilimi İstanbul (spec 0001, R11). */
export const DISPLAY_TIME_ZONE = 'Europe/Istanbul';

const dayFormat = new Intl.DateTimeFormat('tr-TR', {
  timeZone: DISPLAY_TIME_ZONE,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

const timeFormat = new Intl.DateTimeFormat('tr-TR', {
  timeZone: DISPLAY_TIME_ZONE,
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

/** Son kontrol saatini gösterir: aynı (İstanbul) günde "bugün 08:40", değilse "11.12.2026 23:59". */
export function formatCheckedAt(checkedAt: Date, now: Date): string {
  const time = timeFormat.format(checkedAt);
  const day = dayFormat.format(checkedAt);
  return day === dayFormat.format(now) ? tr.time.today(time) : `${day} ${time}`;
}
