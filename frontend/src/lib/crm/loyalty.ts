import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isRecord,
  isText,
  nullableText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export type LoyaltyLedgerEntry = {
  id: string;
  entryType: string;
  points: number;
  balanceAfter: number;
  saleId: string | null;
  note: string | null;
  createdAt: string;
};

export type LoyaltyAccount = {
  customerId: string;
  balance: number;
  balanceCurrencyValue: number;
  entries: LoyaltyLedgerEntry[];
};

export function parseLoyaltyLedgerEntry(value: unknown): LoyaltyLedgerEntry | null {
  if (!isRecord(value)) return null;
  const saleId = nullableText(value.saleId);
  const note = nullableText(value.note);
  const createdAt = parseInstant(value.createdAt);
  if (
    !isText(value.id) ||
    !isText(value.entryType) ||
    !isFiniteNumber(value.points) ||
    !isFiniteNumber(value.balanceAfter) ||
    saleId === undefined ||
    note === undefined ||
    !createdAt
  ) {
    return null;
  }
  return {
    id: value.id,
    entryType: value.entryType,
    points: value.points,
    balanceAfter: value.balanceAfter,
    saleId,
    note,
    createdAt,
  };
}

export function parseLoyaltyAccount(value: unknown): LoyaltyAccount | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.customerId) ||
    !isFiniteNumber(value.balance) ||
    !isFiniteNumber(value.balanceCurrencyValue) ||
    !Array.isArray(value.entries)
  ) {
    return null;
  }
  const entries: LoyaltyLedgerEntry[] = [];
  for (const item of value.entries) {
    const entry = parseLoyaltyLedgerEntry(item);
    if (!entry) return null;
    entries.push(entry);
  }
  return {
    customerId: value.customerId,
    balance: value.balance,
    balanceCurrencyValue: value.balanceCurrencyValue,
    entries,
  };
}

export async function getLoyaltyAccount(
  customerId: string,
  fetchImpl?: FetchLike,
): Promise<LoyaltyAccount> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}/loyalty`, {
    method: "GET",
  });
  const parsed = parseLoyaltyAccount(await readJson(response));
  if (!parsed) throw invalidShape("Invalid loyalty account", "invalid_loyalty_account", response.status);
  return parsed;
}

export async function earnLoyaltyPoints(
  customerId: string,
  points: number,
  note?: string | null,
  fetchImpl?: FetchLike,
): Promise<LoyaltyAccount> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}/loyalty/earn`, {
    method: "POST",
    body: { points, note: note ?? null },
  });
  const parsed = parseLoyaltyAccount(await readJson(response));
  if (!parsed) throw invalidShape("Invalid loyalty account", "invalid_loyalty_account", response.status);
  return parsed;
}

export async function redeemLoyaltyPoints(
  customerId: string,
  points: number,
  note?: string | null,
  fetchImpl?: FetchLike,
): Promise<LoyaltyAccount> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}/loyalty/redeem`, {
    method: "POST",
    body: { points, note: note ?? null },
  });
  const parsed = parseLoyaltyAccount(await readJson(response));
  if (!parsed) throw invalidShape("Invalid loyalty account", "invalid_loyalty_account", response.status);
  return parsed;
}
