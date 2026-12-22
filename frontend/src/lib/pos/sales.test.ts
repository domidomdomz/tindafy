import { describe, expect, it, vi } from "vitest";
import {
  completeSale,
  getOperationalReceipt,
  parseOperationalReceipt,
  parseSale,
} from "./sales";

const sale = {
  id: "s1",
  branchId: "b1",
  cashierUserId: "u1",
  customerId: null,
  status: "Completed",
  subtotal: 100,
  taxTotal: 12,
  grandTotal: 112,
  taxLabel: "VAT",
  taxPercent: 12,
  completedAt: "2026-12-22T01:00:00Z",
  lines: [
    {
      id: "l1",
      lineNumber: 1,
      productId: "p1",
      productVariantId: null,
      productName: "Biogesic",
      sku: "BIO-500",
      quantity: 2,
      unitPrice: 50,
      isTaxable: true,
      lineSubtotal: 100,
      taxAmount: 12,
      lineTotal: 112,
    },
  ],
  payments: [{ id: "pay1", method: "Cash", amount: 112 }],
};

const receipt = {
  saleId: "s1",
  documentKind: "OperationalReceipt",
  disclaimer:
    "This is an operational receipt for store records only. It is not a BIR Official Receipt or Sales Invoice.",
  organizationName: "Demo Botika",
  organizationAddress: "Quezon City",
  currencyCode: "PHP",
  receiptHeader: "Salamat!",
  receiptFooter: "Come again",
  branchId: "b1",
  branchName: "Main",
  branchCode: "MAIN",
  cashierEmail: "cashier@demo.local",
  status: "Completed",
  completedAt: "2026-12-22T01:00:00Z",
  taxLabel: "VAT",
  taxPercent: 12,
  subtotal: 100,
  taxTotal: 12,
  grandTotal: 112,
  lines: [
    {
      lineNumber: 1,
      productName: "Biogesic",
      sku: "BIO-500",
      quantity: 2,
      unitPrice: 50,
      isTaxable: true,
      lineSubtotal: 100,
      taxAmount: 12,
      lineTotal: 112,
    },
  ],
  payments: [{ method: "Cash", amount: 112 }],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseSale", () => {
  it("parses a completed sale", () => {
    expect(parseSale(sale)).toEqual(sale);
  });

  it("rejects malformed payloads", () => {
    expect(parseSale({ id: "s1" })).toBeNull();
  });
});

describe("parseOperationalReceipt", () => {
  it("parses an operational receipt", () => {
    expect(parseOperationalReceipt(receipt)).toEqual(receipt);
  });

  it("rejects malformed payloads", () => {
    expect(parseOperationalReceipt({ saleId: "s1" })).toBeNull();
  });
});

describe("completeSale", () => {
  it("posts cart lines and payments with credentials", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(201, sale));
    await expect(
      completeSale(
        {
          lines: [{ productId: "p1", productVariantId: null, quantity: 2, lotId: null }],
          payments: [{ method: "Cash", amount: 112 }],
        },
        fetchImpl,
      ),
    ).resolves.toEqual(sale);
    expect(fetchImpl).toHaveBeenCalledWith("/api/sales", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        lines: [{ productId: "p1", productVariantId: null, quantity: 2, lotId: null }],
        payments: [{ method: "Cash", amount: 112 }],
      }),
    });
  });
});

describe("getOperationalReceipt", () => {
  it("loads receipt by sale id", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, receipt));
    await expect(getOperationalReceipt("s1", fetchImpl)).resolves.toEqual(receipt);
    expect(fetchImpl).toHaveBeenCalledWith("/api/sales/s1/receipt", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });
});
