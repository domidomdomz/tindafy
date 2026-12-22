import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isRecord,
  isText,
  nullableText,
  readJson,
} from "@/lib/inventory/parse";
import {
  parseSale,
  type CompleteSaleLineInput,
  type CompleteSalePaymentInput,
  type Sale,
} from "./sales";
import type { SyncSaleResult } from "./offline-queue";

export type SyncSaleInput = {
  saleId: string;
  completedAt: string;
  customerId?: string | null;
  loyaltyPointsToRedeem?: number | null;
  lines: CompleteSaleLineInput[];
  payments: CompleteSalePaymentInput[];
};

export type SyncSalesInput = {
  sales: SyncSaleInput[];
};

export type SyncSaleResultResponse = SyncSaleResult & {
  sale: Sale | null;
};

export type SyncSalesResponse = {
  batchId: string;
  requestedCount: number;
  acceptedCount: number;
  duplicateCount: number;
  rejectedCount: number;
  results: SyncSaleResultResponse[];
};

function parseSyncSaleResult(value: unknown): SyncSaleResultResponse | null {
  if (!isRecord(value)) return null;
  const errorCode = nullableText(value.errorCode);
  const errorMessage = nullableText(value.errorMessage);
  if (
    !isText(value.saleId) ||
    !isText(value.outcome) ||
    errorCode === undefined ||
    errorMessage === undefined
  ) {
    return null;
  }

  let sale: Sale | null = null;
  if (value.sale != null) {
    const parsed = parseSale(value.sale);
    if (!parsed) return null;
    sale = parsed;
  }

  return {
    saleId: value.saleId,
    outcome: value.outcome,
    errorCode,
    errorMessage,
    sale,
  };
}

export function parseSyncSalesResponse(value: unknown): SyncSalesResponse | null {
  if (!isRecord(value) || !Array.isArray(value.results)) return null;
  if (
    !isText(value.batchId) ||
    !isFiniteNumber(value.requestedCount) ||
    !isFiniteNumber(value.acceptedCount) ||
    !isFiniteNumber(value.duplicateCount) ||
    !isFiniteNumber(value.rejectedCount)
  ) {
    return null;
  }

  const results: SyncSaleResultResponse[] = [];
  for (const item of value.results) {
    const parsed = parseSyncSaleResult(item);
    if (!parsed) return null;
    results.push(parsed);
  }

  return {
    batchId: value.batchId,
    requestedCount: value.requestedCount,
    acceptedCount: value.acceptedCount,
    duplicateCount: value.duplicateCount,
    rejectedCount: value.rejectedCount,
    results,
  };
}

export async function syncSales(
  input: SyncSalesInput,
  fetchImpl?: FetchLike,
): Promise<SyncSalesResponse> {
  const response = await apiRequest(fetchImpl, "/api/sales/sync", {
    method: "POST",
    body: input,
  });
  const parsed = parseSyncSalesResponse(await readJson(response));
  if (!parsed) throw invalidShape("Invalid sync response", "invalid_sync_response", response.status);
  return parsed;
}

export function toSyncSaleInput(sale: {
  saleId: string;
  completedAt: string;
  customerId?: string | null;
  loyaltyPointsToRedeem?: number | null;
  lines: CompleteSaleLineInput[];
  payments: CompleteSalePaymentInput[];
}): SyncSaleInput {
  return {
    saleId: sale.saleId,
    completedAt: sale.completedAt,
    customerId: sale.customerId ?? null,
    loyaltyPointsToRedeem: sale.loyaltyPointsToRedeem ?? null,
    lines: sale.lines,
    payments: sale.payments,
  };
}
