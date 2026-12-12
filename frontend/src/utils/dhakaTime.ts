const DHAKA_TIMEZONE = 'Asia/Dhaka';

const dhakaDateTimeFormatter = new Intl.DateTimeFormat('en-GB', {
  timeZone: DHAKA_TIMEZONE,
  year: 'numeric',
  month: 'short',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
  hour12: true,
});

const dhakaDateIsoFormatter = new Intl.DateTimeFormat('en-CA', {
  timeZone: DHAKA_TIMEZONE,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
});

const dhakaLocalInputFormatter = new Intl.DateTimeFormat('en-CA', {
  timeZone: DHAKA_TIMEZONE,
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  hour12: false,
});

/**
 * Formats a UTC ISO timestamp in Bangladesh Standard Time (Asia/Dhaka, UTC+6)
 * regardless of the cashier browser's local timezone.
 */
export function formatDhakaDateTime(isoTimestamp: string): string {
  const date = new Date(isoTimestamp);
  if (Number.isNaN(date.getTime())) {
    return isoTimestamp;
  }
  return `${dhakaDateTimeFormatter.format(date)} (BST)`;
}

/**
 * Returns today's calendar date (YYYY-MM-DD) in Asia/Dhaka (UTC+6).
 */
export function getTodayDhakaDate(now: Date = new Date()): string {
  return dhakaDateIsoFormatter.format(now);
}

/**
 * Formats a Date into `YYYY-MM-DDTHH:mm` in Asia/Dhaka for datetime-local inputs.
 */
export function toDhakaDateTimeLocalInput(date: Date = new Date()): string {
  const parts = dhakaLocalInputFormatter.formatToParts(date);
  const map = Object.fromEntries(parts.map((p) => [p.type, p.value]));
  const hour = map.hour === '24' ? '00' : map.hour;
  return `${map.year}-${map.month}-${map.day}T${hour}:${map.minute}`;
}

/**
 * Converts a `YYYY-MM-DDTHH:mm` (or `YYYY-MM-DDTHH:mm:ss`) string interpreted as Asia/Dhaka (+06:00)
 * into a UTC ISO-8601 string for the backend API.
 */
export function dhakaDateTimeLocalToUtcIso(dhakaLocalValue: string): string {
  const trimmed = dhakaLocalValue.trim();
  if (!trimmed) {
    throw new Error('Timestamp value is empty.');
  }

  const normalized = trimmed.length === 16 ? `${trimmed}:00` : trimmed;
  const parsed = new Date(`${normalized}+06:00`);
  if (Number.isNaN(parsed.getTime())) {
    throw new Error('Invalid date and time format.');
  }

  return parsed.toISOString();
}
