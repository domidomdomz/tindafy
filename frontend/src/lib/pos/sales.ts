import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isGuidOrNull,
  isRecord,
  isText,
  nullableText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export type CompleteSaleLineInput = {
  productId: string;
  productVariantId?: string | null;
  quantity: number;
  lotId?: string | null;
};

export type CompleteSalePaymentInput = {
  method: string;
  amount: number;
};

export type CompleteSaleInput = {
  customerId?: string | null;
  loyaltyPointsToRedeem?: number | null;
  lines: CompleteSaleLineInput[];
  payments: CompleteSalePaymentInput[];
};

export type SaleLine = {
  id: string;
  lineNumber: number;
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  isTaxable: boolean;
  lineSubtotal: number;
  taxAmount: number;
  lineTotal: number;
};

export type SalePayment = {
  id: string;
  method: string;
  amount: number;
};

export type Sale = {
  id: string;
  branchId: string;
  cashierUserId: string;
  customerId: string | null;
  status: string;
  subtotal: number;
  taxTotal: number;
  grandTotal: number;
  taxLabel: string;
  taxPercent: number;
  completedAt: string;
  lines: SaleLine[];
  payments: SalePayment[];
};

export type OperationalReceiptLine = {
  lineNumber: number;
  productName: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  isTaxable: boolean;
  lineSubtotal: number;
  taxAmount: number;
  lineTotal: number;
};

export type OperationalReceiptPayment = {
  method: string;
  amount: number;
};

export type OperationalReceipt = {
  saleId: string;
  documentKind: string;
  disclaimer: string;
  organizationName: string;
  organizationAddress: string | null;
  currencyCode: string;
  receiptHeader: string | null;
  receiptFooter: string | null;
  branchId: string;
  branchName: string;
  branchCode: string;
  cashierEmail: string;
  status: string;
  completedAt: string;
  taxLabel: string;
  taxPercent: number;
  subtotal: number;
  taxTotal: number;
  grandTotal: number;
  lines: OperationalReceiptLine[];
  payments: OperationalReceiptPayment[];
};

function parseSaleLine(value: unknown): SaleLine | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.id) ||
    !isFiniteNumber(value.lineNumber) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isFiniteNumber(value.quantity) ||
    !isFiniteNumber(value.unitPrice) ||
    typeof value.isTaxable !== "boolean" ||
    !isFiniteNumber(value.lineSubtotal) ||
    !isFiniteNumber(value.taxAmount) ||
    !isFiniteNumber(value.lineTotal)
  ) {
    return null;
  }
  return {
    id: value.id,
    lineNumber: value.lineNumber,
    productId: value.productId,
    productVariantId: value.productVariantId,
    productName: value.productName,
    sku: value.sku,
    quantity: value.quantity,
    unitPrice: value.unitPrice,
    isTaxable: value.isTaxable,
    lineSubtotal: value.lineSubtotal,
    taxAmount: value.taxAmount,
    lineTotal: value.lineTotal,
  };
}

function parseSalePayment(value: unknown): SalePayment | null {
  if (!isRecord(value)) return null;
  if (!isText(value.id) || !isText(value.method) || !isFiniteNumber(value.amount)) return null;
  return { id: value.id, method: value.method, amount: value.amount };
}

export function parseSale(value: unknown): Sale | null {
  if (!isRecord(value) || !Array.isArray(value.lines) || !Array.isArray(value.payments)) {
    return null;
  }
  const completedAt = parseInstant(value.completedAt);
  const customerId =
    value.customerId === undefined ? null : isGuidOrNull(value.customerId) ? value.customerId : undefined;
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.cashierUserId) ||
    customerId === undefined ||
    !isText(value.status) ||
    !isFiniteNumber(value.subtotal) ||
    !isFiniteNumber(value.taxTotal) ||
    !isFiniteNumber(value.grandTotal) ||
    !isText(value.taxLabel) ||
    !isFiniteNumber(value.taxPercent) ||
    !completedAt
  ) {
    return null;
  }

  const lines: SaleLine[] = [];
  for (const item of value.lines) {
    const line = parseSaleLine(item);
    if (!line) return null;
    lines.push(line);
  }

  const payments: SalePayment[] = [];
  for (const item of value.payments) {
    const payment = parseSalePayment(item);
    if (!payment) return null;
    payments.push(payment);
  }

  return {
    id: value.id,
    branchId: value.branchId,
    cashierUserId: value.cashierUserId,
    customerId,
    status: value.status,
    subtotal: value.subtotal,
    taxTotal: value.taxTotal,
    grandTotal: value.grandTotal,
    taxLabel: value.taxLabel,
    taxPercent: value.taxPercent,
    completedAt,
    lines,
    payments,
  };
}

function parseReceiptLine(value: unknown): OperationalReceiptLine | null {
  if (!isRecord(value)) return null;
  if (
    !isFiniteNumber(value.lineNumber) ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isFiniteNumber(value.quantity) ||
    !isFiniteNumber(value.unitPrice) ||
    typeof value.isTaxable !== "boolean" ||
    !isFiniteNumber(value.lineSubtotal) ||
    !isFiniteNumber(value.taxAmount) ||
    !isFiniteNumber(value.lineTotal)
  ) {
    return null;
  }
  return {
    lineNumber: value.lineNumber,
    productName: value.productName,
    sku: value.sku,
    quantity: value.quantity,
    unitPrice: value.unitPrice,
    isTaxable: value.isTaxable,
    lineSubtotal: value.lineSubtotal,
    taxAmount: value.taxAmount,
    lineTotal: value.lineTotal,
  };
}

function parseReceiptPayment(value: unknown): OperationalReceiptPayment | null {
  if (!isRecord(value)) return null;
  if (!isText(value.method) || !isFiniteNumber(value.amount)) return null;
  return { method: value.method, amount: value.amount };
}

export function parseOperationalReceipt(value: unknown): OperationalReceipt | null {
  if (!isRecord(value) || !Array.isArray(value.lines) || !Array.isArray(value.payments)) {
    return null;
  }

  const organizationAddress = nullableText(value.organizationAddress);
  const receiptHeader = nullableText(value.receiptHeader);
  const receiptFooter = nullableText(value.receiptFooter);
  const completedAt = parseInstant(value.completedAt);

  if (
    !isText(value.saleId) ||
    !isText(value.documentKind) ||
    !isText(value.disclaimer) ||
    !isText(value.organizationName) ||
    organizationAddress === undefined ||
    !isText(value.currencyCode) ||
    receiptHeader === undefined ||
    receiptFooter === undefined ||
    !isText(value.branchId) ||
    !isText(value.branchName) ||
    !isText(value.branchCode) ||
    typeof value.cashierEmail !== "string" ||
    !isText(value.status) ||
    !completedAt ||
    !isText(value.taxLabel) ||
    !isFiniteNumber(value.taxPercent) ||
    !isFiniteNumber(value.subtotal) ||
    !isFiniteNumber(value.taxTotal) ||
    !isFiniteNumber(value.grandTotal)
  ) {
    return null;
  }

  const lines: OperationalReceiptLine[] = [];
  for (const item of value.lines) {
    const line = parseReceiptLine(item);
    if (!line) return null;
    lines.push(line);
  }

  const payments: OperationalReceiptPayment[] = [];
  for (const item of value.payments) {
    const payment = parseReceiptPayment(item);
    if (!payment) return null;
    payments.push(payment);
  }

  return {
    saleId: value.saleId,
    documentKind: value.documentKind,
    disclaimer: value.disclaimer,
    organizationName: value.organizationName,
    organizationAddress,
    currencyCode: value.currencyCode,
    receiptHeader,
    receiptFooter,
    branchId: value.branchId,
    branchName: value.branchName,
    branchCode: value.branchCode,
    cashierEmail: value.cashierEmail,
    status: value.status,
    completedAt,
    taxLabel: value.taxLabel,
    taxPercent: value.taxPercent,
    subtotal: value.subtotal,
    taxTotal: value.taxTotal,
    grandTotal: value.grandTotal,
    lines,
    payments,
  };
}

export async function completeSale(
  input: CompleteSaleInput,
  fetchImpl?: FetchLike,
): Promise<Sale> {
  const response = await apiRequest(fetchImpl, "/api/sales", {
    method: "POST",
    body: input,
  });
  const sale = parseSale(await readJson(response));
  if (!sale) throw invalidShape("Invalid sale", "invalid_sale", response.status);
  return sale;
}

export async function getOperationalReceipt(
  saleId: string,
  fetchImpl?: FetchLike,
): Promise<OperationalReceipt> {
  const response = await apiRequest(fetchImpl, `/api/sales/${saleId}/receipt`, { method: "GET" });
  const receipt = parseOperationalReceipt(await readJson(response));
  if (!receipt) throw invalidShape("Invalid receipt", "invalid_receipt", response.status);
  return receipt;
}
