import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isGuidOrNull,
  isRecord,
  isText,
  parseDateOnly,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export type ReportPeriod = "day" | "week" | "month" | "custom";

export type DashboardKpis = {
  branchId: string | null;
  salesTotalToday: number;
  ticketCountToday: number;
  lowStockCount: number;
  nearExpiryCount: number;
  openTaskCount: number;
};

export type SalesReportSale = {
  id: string;
  completedAt: string;
  branchId: string;
  cashierUserId: string;
  grandTotal: number;
  status: string;
};

export type SalesReport = {
  branchId: string | null;
  period: string;
  fromUtc: string;
  toUtcExclusive: string;
  salesTotal: number;
  ticketCount: number;
  sales: SalesReportSale[];
};

export type InventoryOnHandRow = {
  stockItemId: string;
  branchId: string;
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  quantityOnHand: number;
};

export type InventoryLowStockRow = {
  branchId: string;
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  quantityOnHand: number;
  threshold: number;
};

export type InventoryNearExpiryRow = {
  lotId: string;
  branchId: string;
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  lotCode: string;
  expiryDate: string;
  quantity: number;
};

export type InventoryOpenPoRow = {
  id: string;
  branchId: string;
  supplierId: string;
  supplierName: string;
  number: string;
  status: string;
  expectedDate: string | null;
  orderedAt: string | null;
};

export type InventoryReport = {
  branchId: string | null;
  onHand: InventoryOnHandRow[];
  lowStock: InventoryLowStockRow[];
  nearExpiry: InventoryNearExpiryRow[];
  openPurchaseOrders: InventoryOpenPoRow[];
};

export type SalesReportQuery = {
  period: ReportPeriod;
  from?: string;
  to?: string;
  branchId?: string | null;
  cashierUserId?: string | null;
  productId?: string | null;
};

export function parseDashboardKpis(value: unknown): DashboardKpis | null {
  if (!isRecord(value)) return null;
  const branchId = isGuidOrNull(value.branchId) ? value.branchId : undefined;
  if (
    branchId === undefined ||
    !isFiniteNumber(value.salesTotalToday) ||
    !isFiniteNumber(value.ticketCountToday) ||
    !isFiniteNumber(value.lowStockCount) ||
    !isFiniteNumber(value.nearExpiryCount) ||
    !isFiniteNumber(value.openTaskCount)
  ) {
    return null;
  }
  return {
    branchId,
    salesTotalToday: value.salesTotalToday,
    ticketCountToday: value.ticketCountToday,
    lowStockCount: value.lowStockCount,
    nearExpiryCount: value.nearExpiryCount,
    openTaskCount: value.openTaskCount,
  };
}

function parseSaleRow(value: unknown): SalesReportSale | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.id) ||
    !parseInstant(value.completedAt) ||
    !isText(value.branchId) ||
    !isText(value.cashierUserId) ||
    !isFiniteNumber(value.grandTotal) ||
    !isText(value.status)
  ) {
    return null;
  }
  return {
    id: value.id,
    completedAt: value.completedAt as string,
    branchId: value.branchId,
    cashierUserId: value.cashierUserId,
    grandTotal: value.grandTotal,
    status: value.status,
  };
}

export function parseSalesReport(value: unknown): SalesReport | null {
  if (!isRecord(value)) return null;
  const branchId = isGuidOrNull(value.branchId) ? value.branchId : undefined;
  if (
    branchId === undefined ||
    !isText(value.period) ||
    !parseInstant(value.fromUtc) ||
    !parseInstant(value.toUtcExclusive) ||
    !isFiniteNumber(value.salesTotal) ||
    !isFiniteNumber(value.ticketCount) ||
    !Array.isArray(value.sales)
  ) {
    return null;
  }
  const sales: SalesReportSale[] = [];
  for (const row of value.sales) {
    const parsed = parseSaleRow(row);
    if (!parsed) return null;
    sales.push(parsed);
  }
  return {
    branchId,
    period: value.period,
    fromUtc: value.fromUtc as string,
    toUtcExclusive: value.toUtcExclusive as string,
    salesTotal: value.salesTotal,
    ticketCount: value.ticketCount,
    sales,
  };
}

function parseOnHand(value: unknown): InventoryOnHandRow | null {
  if (!isRecord(value)) return null;
  const productVariantId = isGuidOrNull(value.productVariantId) ? value.productVariantId : undefined;
  if (
    !isText(value.stockItemId) ||
    !isText(value.branchId) ||
    !isText(value.productId) ||
    productVariantId === undefined ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isFiniteNumber(value.quantityOnHand)
  ) {
    return null;
  }
  return {
    stockItemId: value.stockItemId,
    branchId: value.branchId,
    productId: value.productId,
    productVariantId,
    productName: value.productName,
    sku: value.sku,
    quantityOnHand: value.quantityOnHand,
  };
}

function parseLowStock(value: unknown): InventoryLowStockRow | null {
  if (!isRecord(value)) return null;
  const productVariantId = isGuidOrNull(value.productVariantId) ? value.productVariantId : undefined;
  if (
    !isText(value.branchId) ||
    !isText(value.productId) ||
    productVariantId === undefined ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isFiniteNumber(value.quantityOnHand) ||
    !isFiniteNumber(value.threshold)
  ) {
    return null;
  }
  return {
    branchId: value.branchId,
    productId: value.productId,
    productVariantId,
    productName: value.productName,
    sku: value.sku,
    quantityOnHand: value.quantityOnHand,
    threshold: value.threshold,
  };
}

function parseNearExpiry(value: unknown): InventoryNearExpiryRow | null {
  if (!isRecord(value)) return null;
  const productVariantId = isGuidOrNull(value.productVariantId) ? value.productVariantId : undefined;
  const expiryDate = parseDateOnly(value.expiryDate);
  if (
    !isText(value.lotId) ||
    !isText(value.branchId) ||
    !isText(value.productId) ||
    productVariantId === undefined ||
    !isText(value.productName) ||
    !isText(value.sku) ||
    !isText(value.lotCode) ||
    !expiryDate ||
    !isFiniteNumber(value.quantity)
  ) {
    return null;
  }
  return {
    lotId: value.lotId,
    branchId: value.branchId,
    productId: value.productId,
    productVariantId,
    productName: value.productName,
    sku: value.sku,
    lotCode: value.lotCode,
    expiryDate,
    quantity: value.quantity,
  };
}

function parseOpenPo(value: unknown): InventoryOpenPoRow | null {
  if (!isRecord(value)) return null;
  const expectedDate =
    value.expectedDate === null || value.expectedDate === undefined
      ? null
      : parseDateOnly(value.expectedDate);
  const orderedAt =
    value.orderedAt === null || value.orderedAt === undefined
      ? null
      : parseInstant(value.orderedAt);
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.supplierId) ||
    !isText(value.supplierName) ||
    !isText(value.number) ||
    !isText(value.status) ||
    expectedDate === undefined ||
    orderedAt === undefined
  ) {
    return null;
  }
  return {
    id: value.id,
    branchId: value.branchId,
    supplierId: value.supplierId,
    supplierName: value.supplierName,
    number: value.number,
    status: value.status,
    expectedDate,
    orderedAt,
  };
}

export function parseInventoryReport(value: unknown): InventoryReport | null {
  if (!isRecord(value)) return null;
  const branchId = isGuidOrNull(value.branchId) ? value.branchId : undefined;
  if (
    branchId === undefined ||
    !Array.isArray(value.onHand) ||
    !Array.isArray(value.lowStock) ||
    !Array.isArray(value.nearExpiry) ||
    !Array.isArray(value.openPurchaseOrders)
  ) {
    return null;
  }
  const onHand: InventoryOnHandRow[] = [];
  for (const row of value.onHand) {
    const parsed = parseOnHand(row);
    if (!parsed) return null;
    onHand.push(parsed);
  }
  const lowStock: InventoryLowStockRow[] = [];
  for (const row of value.lowStock) {
    const parsed = parseLowStock(row);
    if (!parsed) return null;
    lowStock.push(parsed);
  }
  const nearExpiry: InventoryNearExpiryRow[] = [];
  for (const row of value.nearExpiry) {
    const parsed = parseNearExpiry(row);
    if (!parsed) return null;
    nearExpiry.push(parsed);
  }
  const openPurchaseOrders: InventoryOpenPoRow[] = [];
  for (const row of value.openPurchaseOrders) {
    const parsed = parseOpenPo(row);
    if (!parsed) return null;
    openPurchaseOrders.push(parsed);
  }
  return { branchId, onHand, lowStock, nearExpiry, openPurchaseOrders };
}

export async function getDashboardKpis(
  branchId?: string | null,
  fetchImpl?: FetchLike,
): Promise<DashboardKpis> {
  const params = new URLSearchParams();
  if (branchId) params.set("branchId", branchId);
  const query = params.toString();
  const path = query ? `/api/reports/dashboard?${query}` : "/api/reports/dashboard";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const parsed = parseDashboardKpis(await readJson(response));
  if (!parsed) throw invalidShape("Invalid dashboard", "invalid_dashboard", response.status);
  return parsed;
}

export async function getSalesReport(
  options: SalesReportQuery,
  fetchImpl?: FetchLike,
): Promise<SalesReport> {
  const params = new URLSearchParams();
  params.set("period", options.period);
  if (options.from) params.set("from", options.from);
  if (options.to) params.set("to", options.to);
  if (options.branchId) params.set("branchId", options.branchId);
  if (options.cashierUserId) params.set("cashierUserId", options.cashierUserId);
  if (options.productId) params.set("productId", options.productId);
  const response = await apiRequest(fetchImpl, `/api/reports/sales?${params}`, { method: "GET" });
  const parsed = parseSalesReport(await readJson(response));
  if (!parsed) throw invalidShape("Invalid sales report", "invalid_sales_report", response.status);
  return parsed;
}

export async function getInventoryReport(
  branchId?: string | null,
  fetchImpl?: FetchLike,
): Promise<InventoryReport> {
  const params = new URLSearchParams();
  if (branchId) params.set("branchId", branchId);
  const query = params.toString();
  const path = query ? `/api/reports/inventory?${query}` : "/api/reports/inventory";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const parsed = parseInventoryReport(await readJson(response));
  if (!parsed) {
    throw invalidShape("Invalid inventory report", "invalid_inventory_report", response.status);
  }
  return parsed;
}
