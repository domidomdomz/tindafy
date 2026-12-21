export function formatMoney(amount: number, currencyCode = "PHP"): string {
  const currency = /^[A-Za-z]{3}$/.test(currencyCode) ? currencyCode.toUpperCase() : "PHP";
  try {
    return new Intl.NumberFormat("en-PH", {
      style: "currency",
      currency,
    }).format(amount);
  } catch {
    return `PHP ${amount.toFixed(2)}`;
  }
}

export const ACCENT_FALLBACK = "#1B6B43";

export function safeAccent(value: string | null | undefined): string {
  return value && /^#[0-9A-Fa-f]{6}$/.test(value) ? value : ACCENT_FALLBACK;
}
