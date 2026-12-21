import { roundMoney } from "./money";

export const PAYMENT_METHODS = ["Cash", "GCash", "Card", "BankTransfer", "Other"] as const;

export type PaymentMethod = (typeof PAYMENT_METHODS)[number];

export type PaymentDraft = {
  method: string;
  amount: number;
};

export function isPaymentMethod(value: string): value is PaymentMethod {
  return (PAYMENT_METHODS as readonly string[]).includes(value);
}

export function paymentsCoverTotal(payments: PaymentDraft[], grandTotal: number): boolean {
  if (payments.length === 0) return false;
  let sum = 0;
  for (const payment of payments) {
    if (!isPaymentMethod(payment.method)) return false;
    if (!(payment.amount > 0)) return false;
    sum = roundMoney(sum + payment.amount);
  }
  return sum === roundMoney(grandTotal);
}
