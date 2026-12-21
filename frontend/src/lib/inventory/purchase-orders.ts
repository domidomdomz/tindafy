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
import { isOpenPoStatus } from "./alerts";

export type PurchaseOrderLine = {
  id: string;
  lineNumber: number;
  productId: string;
  productVariantId: string | null;
  orderedQty: number;
  unitCost: number;
  receivedQty: number;
};

export type PurchaseOrder = {
  id: string;
  number: string;
  status: string;
  supplierId: string;
  branchId: string;
  expectedDate: string | null;
  notes: string | null;
  orderedAt: string | null;
  cancelledAt: string | null;
  closedShortAt: string | null;
  createdAt: string;
  updatedAt: string;
  lines: PurchaseOrderLine[];
};

export type PurchaseOrderSummary = {
  id: string;
  number: string;
  status: string;
  supplierId: string;
  branchId: string;
  expectedDate: string | null;
  createdAt: string;
  updatedAt: string;
  lineCount: number;
};

export type PurchaseOrderLineWrite = {
  productId: string;
  productVariantId?: string | null;
  orderedQty: number;
  unitCost: number;
};

export type PurchaseOrderWrite = {
  supplierId: string;
  branchId: string;
  expectedDate?: string | null;
  notes?: string | null;
  lines: PurchaseOrderLineWrite[];
};

export type ReceiveGoodsLine = {
  purchaseOrderLineId: string;
  quantity: number;
  lotCode?: string | null;
  expiryDate?: string | null;
};

export type ReceiveGoodsInput = {
  supplierInvoiceRef?: string | null;
  receivedAt?: string | null;
  lines: ReceiveGoodsLine[];
};

export type GoodsReceiptLine = {
  id: string;
  purchaseOrderLineId: string;
  productId: string;
  productVariantId: string | null;
  quantity: number;
  unitCost: number;
  lotCode: string | null;
  expiryDate: string | null;
  lotId: string | null;
};

export type GoodsReceipt = {
  id: string;
  purchaseOrderId: string;
  branchId: string;
  supplierInvoiceRef: string | null;
  receivedAt: string;
  lines: GoodsReceiptLine[];
};

function parseLine(value: unknown): PurchaseOrderLine | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.id) ||
    !isFiniteNumber(value.lineNumber) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isFiniteNumber(value.orderedQty) ||
    !isFiniteNumber(value.unitCost) ||
    !isFiniteNumber(value.receivedQty)
  ) {
    return null;
  }
  return {
    id: value.id,
    lineNumber: value.lineNumber,
    productId: value.productId,
    productVariantId: value.productVariantId,
    orderedQty: value.orderedQty,
    unitCost: value.unitCost,
    receivedQty: value.receivedQty,
  };
}

export function parsePurchaseOrderSummary(value: unknown): PurchaseOrderSummary | null {
  if (!isRecord(value)) return null;
  const expectedDate = parseDateOnly(value.expectedDate);
  const createdAt = parseInstant(value.createdAt);
  const updatedAt = parseInstant(value.updatedAt);
  if (
    !isText(value.id) ||
    !isText(value.number) ||
    !isText(value.status) ||
    !isText(value.supplierId) ||
    !isText(value.branchId) ||
    expectedDate === undefined ||
    createdAt === undefined ||
    createdAt === null ||
    updatedAt === undefined ||
    updatedAt === null ||
    !isFiniteNumber(value.lineCount)
  ) {
    return null;
  }
  return {
    id: value.id,
    number: value.number,
    status: value.status,
    supplierId: value.supplierId,
    branchId: value.branchId,
    expectedDate,
    createdAt,
    updatedAt,
    lineCount: value.lineCount,
  };
}

export function parsePurchaseOrderSummaries(value: unknown): PurchaseOrderSummary[] | null {
  if (!Array.isArray(value)) return null;
  const items: PurchaseOrderSummary[] = [];
  for (const item of value) {
    const parsed = parsePurchaseOrderSummary(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export function parsePurchaseOrder(value: unknown): PurchaseOrder | null {
  if (!isRecord(value) || !Array.isArray(value.lines)) return null;
  const expectedDate = parseDateOnly(value.expectedDate);
  const notes = nullableText(value.notes);
  const orderedAt = parseInstant(value.orderedAt);
  const cancelledAt = parseInstant(value.cancelledAt);
  const closedShortAt = parseInstant(value.closedShortAt);
  const createdAt = parseInstant(value.createdAt);
  const updatedAt = parseInstant(value.updatedAt);
  if (
    !isText(value.id) ||
    !isText(value.number) ||
    !isText(value.status) ||
    !isText(value.supplierId) ||
    !isText(value.branchId) ||
    expectedDate === undefined ||
    notes === undefined ||
    orderedAt === undefined ||
    cancelledAt === undefined ||
    closedShortAt === undefined ||
    createdAt === undefined ||
    createdAt === null ||
    updatedAt === undefined ||
    updatedAt === null
  ) {
    return null;
  }

  const lines: PurchaseOrderLine[] = [];
  for (const item of value.lines) {
    const line = parseLine(item);
    if (!line) return null;
    lines.push(line);
  }

  return {
    id: value.id,
    number: value.number,
    status: value.status,
    supplierId: value.supplierId,
    branchId: value.branchId,
    expectedDate,
    notes,
    orderedAt,
    cancelledAt,
    closedShortAt,
    createdAt,
    updatedAt,
    lines,
  };
}

function parseReceiptLine(value: unknown): GoodsReceiptLine | null {
  if (!isRecord(value)) return null;
  const lotCode = nullableText(value.lotCode);
  const expiryDate = parseDateOnly(value.expiryDate);
  if (
    !isText(value.id) ||
    !isText(value.purchaseOrderLineId) ||
    !isText(value.productId) ||
    !isGuidOrNull(value.productVariantId) ||
    !isFiniteNumber(value.quantity) ||
    !isFiniteNumber(value.unitCost) ||
    lotCode === undefined ||
    expiryDate === undefined ||
    !isGuidOrNull(value.lotId)
  ) {
    return null;
  }
  return {
    id: value.id,
    purchaseOrderLineId: value.purchaseOrderLineId,
    productId: value.productId,
    productVariantId: value.productVariantId,
    quantity: value.quantity,
    unitCost: value.unitCost,
    lotCode,
    expiryDate,
    lotId: value.lotId,
  };
}

export function parseGoodsReceipt(value: unknown): GoodsReceipt | null {
  if (!isRecord(value) || !Array.isArray(value.lines)) return null;
  const supplierInvoiceRef = nullableText(value.supplierInvoiceRef);
  const receivedAt = parseInstant(value.receivedAt);
  if (
    !isText(value.id) ||
    !isText(value.purchaseOrderId) ||
    !isText(value.branchId) ||
    supplierInvoiceRef === undefined ||
    receivedAt === undefined ||
    receivedAt === null
  ) {
    return null;
  }
  const lines: GoodsReceiptLine[] = [];
  for (const item of value.lines) {
    const line = parseReceiptLine(item);
    if (!line) return null;
    lines.push(line);
  }
  return {
    id: value.id,
    purchaseOrderId: value.purchaseOrderId,
    branchId: value.branchId,
    supplierInvoiceRef,
    receivedAt,
    lines,
  };
}

export function remainingQty(line: PurchaseOrderLine): number {
  return Math.max(0, line.orderedQty - line.receivedQty);
}

export function filterOpenPurchaseOrders(items: PurchaseOrderSummary[]): PurchaseOrderSummary[] {
  return items.filter((item) => isOpenPoStatus(item.status));
}

export async function listPurchaseOrders(
  filters?: { status?: string; supplierId?: string; branchId?: string },
  fetchImpl?: FetchLike,
): Promise<PurchaseOrderSummary[]> {
  const params = new URLSearchParams();
  if (filters?.status) params.set("status", filters.status);
  if (filters?.supplierId) params.set("supplierId", filters.supplierId);
  if (filters?.branchId) params.set("branchId", filters.branchId);
  const query = params.toString();
  const path = query.length > 0 ? `/api/purchase-orders?${query}` : "/api/purchase-orders";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parsePurchaseOrderSummaries(await readJson(response));
  if (!items) throw invalidShape("Invalid purchase orders", "invalid_purchase_orders", response.status);
  return items;
}

export async function getPurchaseOrder(
  purchaseOrderId: string,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}`, {
    method: "GET",
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}

export async function createPurchaseOrder(
  input: PurchaseOrderWrite,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, "/api/purchase-orders", {
    method: "POST",
    body: input,
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}

export async function updatePurchaseOrder(
  purchaseOrderId: string,
  input: PurchaseOrderWrite,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}`, {
    method: "PUT",
    body: input,
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}

export async function orderPurchaseOrder(
  purchaseOrderId: string,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}/order`, {
    method: "POST",
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}

export async function cancelPurchaseOrder(
  purchaseOrderId: string,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}/cancel`, {
    method: "POST",
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}

export async function receivePurchaseOrder(
  purchaseOrderId: string,
  input: ReceiveGoodsInput,
  fetchImpl?: FetchLike,
): Promise<GoodsReceipt> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}/receive`, {
    method: "POST",
    body: input,
  });
  const receipt = parseGoodsReceipt(await readJson(response));
  if (!receipt) throw invalidShape("Invalid goods receipt", "invalid_goods_receipt", response.status);
  return receipt;
}

export async function closeShortPurchaseOrder(
  purchaseOrderId: string,
  fetchImpl?: FetchLike,
): Promise<PurchaseOrder> {
  const response = await apiRequest(fetchImpl, `/api/purchase-orders/${purchaseOrderId}/close-short`, {
    method: "POST",
  });
  const po = parsePurchaseOrder(await readJson(response));
  if (!po) throw invalidShape("Invalid purchase order", "invalid_purchase_order", response.status);
  return po;
}
