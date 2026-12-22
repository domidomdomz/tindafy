import { describe, expect, it, vi } from "vitest";
import { parseSyncSalesResponse, syncSales } from "./sync";

const syncBody = {
  batchId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
  requestedCount: 2,
  acceptedCount: 1,
  duplicateCount: 0,
  rejectedCount: 1,
  results: [
    {
      saleId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
      outcome: "Accepted",
      errorCode: null,
      errorMessage: null,
      sale: {
        id: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
        branchId: "b1",
        cashierUserId: "u1",
        customerId: null,
        status: "Completed",
        subtotal: 50,
        taxTotal: 0,
        grandTotal: 50,
        taxLabel: "VAT",
        taxPercent: 0,
        completedAt: "2026-12-22T01:00:00Z",
        lines: [
          {
            id: "l1",
            lineNumber: 1,
            productId: "p1",
            productVariantId: null,
            productName: "Item",
            sku: "SKU-1",
            quantity: 1,
            unitPrice: 50,
            isTaxable: false,
            lineSubtotal: 50,
            taxAmount: 0,
            lineTotal: 50,
          },
        ],
        payments: [{ id: "pay1", method: "Cash", amount: 50 }],
      },
    },
    {
      saleId: "cccccccc-cccc-4ccc-8ccc-cccccccccccc",
      outcome: "Rejected",
      errorCode: "insufficient_stock",
      errorMessage: "Not enough on-hand",
      sale: null,
    },
  ],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseSyncSalesResponse", () => {
  it("parses a sync batch response", () => {
    const parsed = parseSyncSalesResponse(syncBody);
    expect(parsed?.batchId).toBe(syncBody.batchId);
    expect(parsed?.acceptedCount).toBe(1);
    expect(parsed?.rejectedCount).toBe(1);
    expect(parsed?.results).toHaveLength(2);
    expect(parsed?.results[0]?.outcome).toBe("Accepted");
    expect(parsed?.results[0]?.sale?.grandTotal).toBe(50);
    expect(parsed?.results[1]?.errorCode).toBe("insufficient_stock");
  });

  it("rejects invalid shapes", () => {
    expect(parseSyncSalesResponse({})).toBeNull();
    expect(parseSyncSalesResponse({ ...syncBody, results: "nope" })).toBeNull();
  });
});

describe("syncSales", () => {
  it("POSTs pending sales to /api/sales/sync", async () => {
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, syncBody));
    const response = await syncSales(
      {
        sales: [
          {
            saleId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
            completedAt: "2026-12-22T01:00:00Z",
            lines: [{ productId: "p1", quantity: 1 }],
            payments: [{ method: "Cash", amount: 50 }],
          },
        ],
      },
      fetchImpl,
    );

    expect(fetchImpl).toHaveBeenCalledWith(
      "/api/sales/sync",
      expect.objectContaining({ method: "POST", credentials: "include" }),
    );
    expect(response.batchId).toBe(syncBody.batchId);
    expect(response.results[1]?.outcome).toBe("Rejected");
  });
});
