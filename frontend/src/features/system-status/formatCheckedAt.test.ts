import { formatCheckedAt } from './formatCheckedAt';

describe('formatCheckedAt', () => {
  it('R11_same_istanbul_day_shows_today_and_local_time', () => {
    // 05:40 UTC = 08:40 İstanbul (UTC+3).
    const checkedAt = new Date('2026-12-12T05:40:00Z');
    const now = new Date('2026-12-12T09:00:00Z');

    expect(formatCheckedAt(checkedAt, now)).toBe('bugün 08:40');
  });

  it('R11_day_boundary_follows_istanbul_not_utc', () => {
    // 21:30 UTC 11 Aralık = 00:30 İstanbul 12 Aralık → İstanbul'da "bugün".
    const checkedAt = new Date('2026-12-11T21:30:00Z');
    const now = new Date('2026-12-12T06:00:00Z');

    expect(formatCheckedAt(checkedAt, now)).toBe('bugün 00:30');
  });

  it('R11_previous_istanbul_day_shows_date', () => {
    // 20:59 UTC 11 Aralık = 23:59 İstanbul 11 Aralık; şimdi İstanbul'da 12 Aralık.
    const checkedAt = new Date('2026-12-11T20:59:00Z');
    const now = new Date('2026-12-12T06:00:00Z');

    expect(formatCheckedAt(checkedAt, now)).toBe('11.12.2026 23:59');
  });
});
