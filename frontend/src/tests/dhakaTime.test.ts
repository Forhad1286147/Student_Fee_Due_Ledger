import { describe, expect, it } from 'vitest';
import {
  dhakaDateTimeLocalToUtcIso,
  formatDhakaDateTime,
  getTodayDhakaDate,
} from '../utils/dhakaTime';

describe('dhakaTime', () => {
  it('converts UTC midnight boundary into Asia/Dhaka date', () => {
    expect(getTodayDhakaDate(new Date('2026-12-10T17:59:59Z'))).toBe('2026-12-10');
    expect(getTodayDhakaDate(new Date('2026-12-10T18:00:00Z'))).toBe('2026-12-11');
  });

  it('converts Asia/Dhaka datetime-local input to UTC ISO string', () => {
    expect(dhakaDateTimeLocalToUtcIso('2026-12-11T00:00')).toBe('2026-12-10T18:00:00.000Z');
  });

  it('formats timestamps explicitly in Bangladesh time (Asia/Dhaka)', () => {
    const formatted = formatDhakaDateTime('2026-12-10T18:15:00Z');
    expect(formatted).toContain('11 Dec 2026');
    expect(formatted).toContain('(BST)');
  });
});
