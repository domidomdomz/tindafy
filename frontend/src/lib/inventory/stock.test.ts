import { describe, expect, it, vi } from "vitest";
import { adjustStock, listNearExpiry, parseNearExpiryLots, parseStockItems } from "./stock";

const stockItem = {
  id: "s1",
  branchId: "b1",
  productId: "p1",
  productVariantId: null,
  quantityOnHand: 12.5,
};

const nearExpiry = {
  id: "l1",
  branchId: "b1",
  productId: "p1",
  productVariantId: null,
  productName: "Biogesic",
  sku: "BIO-500",
  lotCode: "L-01",
  expiryDate: "2026-12-31",
  quantity: 4,
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseStockItems", () => {
  it("parses on-hand rows", () => {
    expect(parseStockItems([stockItem])).toEqual([stockItem]);
  });
});

describe("parseNearExpiryLots", () => {
  it("normalizes DateOnly expiry strings", () => {
    expect(parseNearExpiryLots([{ ...nearExpiry, expiryDate: "2026-12-31T00:00:00" }])).toEqual([
      nearExpiry,
    ]);
  });
});

describe("stock requests", () => {
  it("loads near-expiry lots", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, [nearExpiry]));
    await expect(listNearExpiry(fetchImpl)).resolves.toEqual([nearExpiry]);
  });

  it("posts an adjustment", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, stockItem));
    await expect(
      adjustStock({ productId: "p1", quantityDelta: -1, reason: "Count" }, fetchImpl),
    ).resolves.toEqual(stockItem);
    expect(fetchImpl).toHaveBeenCalledWith("/api/inventory/adjust", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ productId: "p1", quantityDelta: -1, reason: "Count" }),
    });
  });
});
