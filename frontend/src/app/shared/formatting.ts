/** Format arguments for Angular's number/percent/date pipes – the single place these strings are defined. */
export const DisplayFormats = {
  date: 'yyyy-MM-dd',
  dateTime: 'yyyy-MM-dd HH:mm',
  money: '1.2-2',
  number: '1.0-2',
  percent: '1.0-1'
} as const;

/** Number formatting for KPI cards (tables use Angular pipes). */
const Locale = 'en-US';
const PercentMultiplier = 100;

export function money(value: number | null | undefined, currency = ''): string {
  if (value === null || value === undefined) return '–';
  const amount = value.toLocaleString(Locale, { minimumFractionDigits: 0, maximumFractionDigits: 0 });
  return currency ? `${amount} ${currency}` : amount;
}

export function percent(rate: number | null | undefined): string {
  return rate === null || rate === undefined ? '–' : `${(rate * PercentMultiplier).toFixed(1)} %`;
}

export function count(value: number | null | undefined): string {
  return value === null || value === undefined ? '–' : value.toLocaleString(Locale);
}

export function monthLabel(year: number, month: number): string {
  return new Date(year, month - 1, 1).toLocaleString(Locale, { month: 'short', year: '2-digit' });
}

export function today(): string {
  return new Date().toISOString().slice(0, 10);
}
