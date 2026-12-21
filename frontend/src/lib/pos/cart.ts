import { roundMoney } from "./money";

export type CartLine = {
  key: string;
  productId: string;
  productVariantId: string | null;
  lotId: string | null;
  name: string;
  sku: string;
  unitPrice: number;
  isTaxable: boolean;
  quantity: number;
};

export type CartLineTotals = {
  key: string;
  lineSubtotal: number;
  taxAmount: number;
  lineTotal: number;
};

export type CartTotals = {
  lines: CartLineTotals[];
  subtotal: number;
  taxTotal: number;
  grandTotal: number;
};

export function cartLineKey(
  productId: string,
  productVariantId: string | null,
  lotId: string | null,
): string {
  return `${productId}:${productVariantId ?? ""}:${lotId ?? ""}`;
}

export function addCartLine(
  lines: CartLine[],
  input: Omit<CartLine, "key"> & { key?: string },
): CartLine[] {
  const key = input.key ?? cartLineKey(input.productId, input.productVariantId, input.lotId);
  const existing = lines.find((line) => line.key === key);
  if (!existing) {
    return [...lines, { ...input, key, quantity: input.quantity }];
  }
  return lines.map((line) =>
    line.key === key ? { ...line, quantity: line.quantity + input.quantity } : line,
  );
}

export function setCartLineQuantity(lines: CartLine[], key: string, quantity: number): CartLine[] {
  if (quantity <= 0) return removeCartLine(lines, key);
  return lines.map((line) => (line.key === key ? { ...line, quantity } : line));
}

export function removeCartLine(lines: CartLine[], key: string): CartLine[] {
  return lines.filter((line) => line.key !== key);
}

export function calculateCartTotals(lines: CartLine[], taxPercent: number): CartTotals {
  if (lines.length === 0) {
    return { lines: [], subtotal: 0, taxTotal: 0, grandTotal: 0 };
  }

  const computed: CartLineTotals[] = lines.map((line) => {
    const lineSubtotal = roundMoney(line.quantity * line.unitPrice);
    const taxAmount = line.isTaxable ? roundMoney((lineSubtotal * taxPercent) / 100) : 0;
    const lineTotal = roundMoney(lineSubtotal + taxAmount);
    return { key: line.key, lineSubtotal, taxAmount, lineTotal };
  });

  return {
    lines: computed,
    subtotal: roundMoney(computed.reduce((sum, line) => sum + line.lineSubtotal, 0)),
    taxTotal: roundMoney(computed.reduce((sum, line) => sum + line.taxAmount, 0)),
    grandTotal: roundMoney(computed.reduce((sum, line) => sum + line.lineTotal, 0)),
  };
}
