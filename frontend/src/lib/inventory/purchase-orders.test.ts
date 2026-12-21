import { describe, expect, it, vi } from "vitest";
import {
  filterOpenPurchaseOrders,
  parsePurchaseOrder,
  parsePurchaseOrderSummaries,
  receivePurchaseOrder,
  remainingQty,
} from "./purchase-orders";

const summary = {
  id: "po1",
  number: "PO-2026-0001",
  status: "Ordered",
  supplierId: "sup1",
  branchId: "b1",
  expectedDate: "2026-12-25",
  createdAt: "2026-12-20T01:00:00Z",
  updatedAt: "2026-12-20T01:00:00Z",
  lineCount: 1,
};

const purchaseOrder = {
  id: summary.id,
  number: summary.number,
  status: summary.status,
  supplierId: summary.supplierId,
  branchId: summary.branchId,
  expectedDate: summary.expectedDate,
  notes: null,
  orderedAt: "2026-12-20T02:00:00Z",
  cancelledAt: null,
  closedShortAt: null,
  createdAt: summary.createdAt,
  updatedAt: summary.updatedAt,
  lines: [
    {
      id: "line1",
      lineNumber: 1,
      productId: "p1",
      productVariantId: null,
      orderedQty: 10,
      unitCost: 5,
      receivedQty: 4,
    },
  ],
};

const receipt = {
  id: "gr1",
  purchaseOrderId: "po1",
  branchId: "b1",
  supplierInvoiceRef: "DR-9",
  receivedAt: "2026-12-21T08:00:00Z",
  lines: [
    {
      id: "grl1",
      purchaseOrderLineId: "line1",
      productId: "p1",
      productVariantId: null,
      quantity: 2,
      unitCost: 5,
      lotCode: "L-2",
      expiryDate: "2027-01-01",
      lotId: "lot1",
    },
  ],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parsePurchaseOrderSummaries", () => {
  it("parses summary rows", () => {
    expect(parsePurchaseOrderSummaries([summary])).toEqual([summary]);
  });
});

describe("parsePurchaseOrder", () => {
  it("parses a full purchase order", () => {
    expect(parsePurchaseOrder(purchaseOrder)).toEqual(purchaseOrder);
  });
});

describe("filterOpenPurchaseOrders", () => {
  it("keeps Ordered and PartiallyReceived only", () => {
    expect(
      filterOpenPurchaseOrders([
        summary,
        { ...summary, id: "po2", status: "Draft" },
        { ...summary, id: "po3", status: "PartiallyReceived" },
        { ...summary, id: "po4", status: "Received" },
      ]).map((row) => row.id),
    ).toEqual(["po1", "po3"]);
  });
});

describe("remainingQty", () => {
  it("computes unordered remainder", () => {
    expect(remainingQty(purchaseOrder.lines[0]!)).toBe(6);
  });
});

describe("receivePurchaseOrder", () => {
  it("posts receive lines", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, receipt));
    await expect(
      receivePurchaseOrder(
        "po1",
        {
          supplierInvoiceRef: "DR-9",
          lines: [{ purchaseOrderLineId: "line1", quantity: 2, lotCode: "L-2", expiryDate: "2027-01-01" }],
        },
        fetchImpl,
      ),
    ).resolves.toEqual(receipt);
  });
});
