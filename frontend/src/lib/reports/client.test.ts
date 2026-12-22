import { describe, expect, it, vi } from "vitest";
import { hasReportsAccess } from "./access";
import {
  getDashboardKpis,
  getInventoryReport,
  getSalesReport,
  parseDashboardKpis,
  parseInventoryReport,
  parseSalesReport,
} from "./client";

const dashboard = {
  branchId: null,
  salesTotalToday: 120.5,
  ticketCountToday: 3,
  lowStockCount: 2,
  nearExpiryCount: 1,
  openTaskCount: 4,
};

const salesReport = {
  branchId: "b1",
  period: "day",
  fromUtc: "2026-12-22T00:00:00Z",
  toUtcExclusive: "2026-12-23T00:00:00Z",
  salesTotal: 80,
  ticketCount: 2,
  sales: [
    {
      id: "s1",
      completedAt: "2026-12-22T10:00:00Z",
      branchId: "b1",
      cashierUserId: "u1",
      grandTotal: 80,
      status: "Completed",
    },
  ],
};

const inventoryReport = {
  branchId: "b1",
  onHand: [
    {
      stockItemId: "st1",
      branchId: "b1",
      productId: "p1",
      productVariantId: null,
      productName: "Biogesic",
      sku: "BIO-1",
      quantityOnHand: 2,
    },
  ],
  lowStock: [
    {
      branchId: "b1",
      productId: "p1",
      productVariantId: null,
      productName: "Biogesic",
      sku: "BIO-1",
      quantityOnHand: 2,
      threshold: 5,
    },
  ],
  nearExpiry: [
    {
      lotId: "l1",
      branchId: "b1",
      productId: "p1",
      productVariantId: null,
      productName: "Biogesic",
      sku: "BIO-1",
      lotCode: "NEAR",
      expiryDate: "2026-12-28",
      quantity: 2,
    },
  ],
  openPurchaseOrders: [
    {
      id: "po1",
      branchId: "b1",
      supplierId: "sup1",
      supplierName: "Metro Drug",
      number: "PO-2026-0001",
      status: "Ordered",
      expectedDate: null,
      orderedAt: "2026-12-20T08:00:00Z",
    },
  ],
};

function jsonResponse(status: number, body?: unknown) {
  if (body === undefined) return new Response(null, { status });
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("hasReportsAccess", () => {
  it("allows Owner and Manager only", () => {
    expect(hasReportsAccess("Owner")).toBe(true);
    expect(hasReportsAccess("Manager")).toBe(true);
    expect(hasReportsAccess("Cashier")).toBe(false);
    expect(hasReportsAccess("Inventory")).toBe(false);
  });
});

describe("parseDashboardKpis", () => {
  it("parses KPI payload", () => {
    expect(parseDashboardKpis(dashboard)).toEqual(dashboard);
  });

  it("rejects invalid shapes", () => {
    expect(parseDashboardKpis({ ...dashboard, ticketCountToday: "x" })).toBeNull();
  });
});

describe("parseSalesReport / parseInventoryReport", () => {
  it("parses sales and inventory reports", () => {
    expect(parseSalesReport(salesReport)).toEqual(salesReport);
    expect(parseInventoryReport(inventoryReport)).toEqual(inventoryReport);
  });
});

describe("report fetch helpers", () => {
  it("requests dashboard, sales, and inventory endpoints", async () => {
    const fetchImpl = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(200, dashboard))
      .mockResolvedValueOnce(jsonResponse(200, salesReport))
      .mockResolvedValueOnce(jsonResponse(200, inventoryReport));

    await expect(getDashboardKpis(null, fetchImpl)).resolves.toEqual(dashboard);
    await expect(getSalesReport({ period: "day", branchId: "b1" }, fetchImpl)).resolves.toMatchObject({
      salesTotal: 80,
    });
    await expect(getInventoryReport("b1", fetchImpl)).resolves.toMatchObject({
      lowStock: [{ sku: "BIO-1" }],
    });

    expect(fetchImpl.mock.calls[0][0]).toContain("/api/reports/dashboard");
    expect(String(fetchImpl.mock.calls[1][0])).toContain("period=day");
    expect(String(fetchImpl.mock.calls[2][0])).toContain("branchId=b1");
  });
});
