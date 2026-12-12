const takaFormatter = new Intl.NumberFormat('en-US', {
  maximumFractionDigits: 0,
});

export function formatTaka(amount: number): string {
  const sign = amount < 0 ? '-' : '';
  return `${sign}৳ ${takaFormatter.format(Math.abs(amount))}`;
}
