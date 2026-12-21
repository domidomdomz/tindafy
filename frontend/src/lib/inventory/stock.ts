import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isGuidOrNull,
  isRecord,
  isText,
  nullableText,
  parseDateOnly,
  parseInstant,
  readJson,
} from "./parse";

export type StockItem = {
  id: string;
  branchId: string;
  productId: string;
  productVariantId: string | null;
  quantityOnHand: number;
};

export type StockMovement = {
  id: string;
  type: string;
  quantityDelta: number;
  quantityAfter: number;
  reason: string | null;
  createdAt: string;
};

export type Lot = {
  id: string;
  branchId: string;
  productId: string;
  productVariantId: string | null;
  lotCode: string;
  expiryDate: string;
  quantity: number;
};

export type NearExpiryLot = {
  id: string;
  branchId: string;
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  lotCode: string;
  expiryDate: string;
  quantity: number;
};

export type AdjustStockInput = {
  productId: string;
  productVariantId?: string | null;
  quantityDelta: number;
  reason?: string | null;
};

export function parseStockItem(value: unknown): StockItem | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isFiniteNumber(value.quantityOnHand)
  ) {
    return null;
  }
  return {
    id: value.id,
    branchId: value.branchId,
    productId: value.productId,
    productVariantId: value.productVariantId,
    quantityOnHand: value.quantityOnHand,
  };
}

export function parseStockItems(value: unknown): StockItem[] | null {
  if (!Array.isArray(value)) return null;
  const items: StockItem[] = [];
  for (const item of value) {
    const parsed = parseStockItem(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export function parseNearExpiryLot(value: unknown): NearExpiryLot | null {
  if (!isRecord(value)) return null;
  const expiryDate = parseDateOnly(value.expiryDate);
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isText(value.lotCode) ||
    expiryDate === undefined ||
    expiryDate === null ||
    !isFiniteNumber(value.quantity)
  ) {
    return null;
  }
  return {
    id: value.id,
    branchId: value.branchId,
    productId: value.productId,
    productVariantId: value.productVariantId,
    productName: value.productName,
    sku: value.sku,
    lotCode: value.lotCode,
    expiryDate,
    quantity: value.quantity,
  };
}

export function parseNearExpiryLots(value: unknown): NearExpiryLot[] | null {
  if (!Array.isArray(value)) return null;
  const items: NearExpiryLot[] = [];
  for (const item of value) {
    const parsed = parseNearExpiryLot(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

function parseMovement(value: unknown): StockMovement | null {
  if (!isRecord(value)) return null;
  const reason = nullableText(value.reason);
  const createdAt = parseInstant(value.createdAt);
  if (
    !isText(value.id) ||
    !isText(value.type) ||
    !isFiniteNumber(value.quantityDelta) ||
    !isFiniteNumber(value.quantityAfter) ||
    reason === undefined ||
    createdAt === undefined ||
    createdAt === null
  ) {
    return null;
  }
  return {
    id: value.id,
    type: value.type,
    quantityDelta: value.quantityDelta,
    quantityAfter: value.quantityAfter,
    reason,
    createdAt,
  };
}

export function parseStockMovements(value: unknown): StockMovement[] | null {
  if (!Array.isArray(value)) return null;
  const items: StockMovement[] = [];
  for (const item of value) {
    const parsed = parseMovement(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export function parseLot(value: unknown): Lot | null {
  if (!isRecord(value)) return null;
  const expiryDate = parseDateOnly(value.expiryDate);
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isText(value.lotCode) ||
    expiryDate === undefined ||
    expiryDate === null ||
    !isFiniteNumber(value.quantity)
  ) {
    return null;
  }
  return {
    id: value.id,
    branchId: value.branchId,
    productId: value.productId,
    productVariantId: value.productVariantId,
    lotCode: value.lotCode,
    expiryDate,
    quantity: value.quantity,
  };
}

export function parseLots(value: unknown): Lot[] | null {
  if (!Array.isArray(value)) return null;
  const items: Lot[] = [];
  for (const item of value) {
    const parsed = parseLot(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export async function listStock(fetchImpl?: FetchLike): Promise<StockItem[]> {
  const response = await apiRequest(fetchImpl, "/api/inventory/stock", { method: "GET" });
  const items = parseStockItems(await readJson(response));
  if (!items) throw invalidShape("Invalid stock", "invalid_stock", response.status);
  return items;
}

export async function listNearExpiry(fetchImpl?: FetchLike): Promise<NearExpiryLot[]> {
  const response = await apiRequest(fetchImpl, "/api/inventory/near-expiry", { method: "GET" });
  const items = parseNearExpiryLots(await readJson(response));
  if (!items) throw invalidShape("Invalid near-expiry", "invalid_near_expiry", response.status);
  return items;
}

export async function listLots(
  filters?: { productId?: string; productVariantId?: string },
  fetchImpl?: FetchLike,
): Promise<Lot[]> {
  const params = new URLSearchParams();
  if (filters?.productId) params.set("productId", filters.productId);
  if (filters?.productVariantId) params.set("productVariantId", filters.productVariantId);
  const query = params.toString();
  const path = query.length > 0 ? `/api/inventory/lots?${query}` : "/api/inventory/lots";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parseLots(await readJson(response));
  if (!items) throw invalidShape("Invalid lots", "invalid_lots", response.status);
  return items;
}

export async function listMovements(
  stockItemId: string,
  fetchImpl?: FetchLike,
): Promise<StockMovement[]> {
  const response = await apiRequest(fetchImpl, `/api/inventory/stock/${stockItemId}/movements`, {
    method: "GET",
  });
  const items = parseStockMovements(await readJson(response));
  if (!items) throw invalidShape("Invalid movements", "invalid_movements", response.status);
  return items;
}

export async function adjustStock(input: AdjustStockInput, fetchImpl?: FetchLike): Promise<StockItem> {
  const response = await apiRequest(fetchImpl, "/api/inventory/adjust", {
    method: "POST",
    body: input,
  });
  const item = parseStockItem(await readJson(response));
  if (!item) throw invalidShape("Invalid stock", "invalid_stock", response.status);
  return item;
}
