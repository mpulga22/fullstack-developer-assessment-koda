/**
 * Helpers for the API's `yyyy-MM-dd` dates.
 *
 * These are calendar dates with no time zone. `new Date('2026-08-10')` would parse
 * them as UTC midnight and display the day before in any western time zone, so the
 * parts are read by hand instead.
 */

export function formatDate(value: string | null): string {
  if (!value) {
    return '—';
  }

  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) {
    return value;
  }

  return new Date(year, month - 1, day).toLocaleDateString(undefined, {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  });
}

/** Today as `yyyy-MM-dd` in the browser's own time zone. */
export function todayIso(): string {
  const now = new Date();
  const pad = (part: number) => String(part).padStart(2, '0');

  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
