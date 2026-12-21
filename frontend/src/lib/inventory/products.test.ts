import { describe, expect, it, vi } from "vitest";
import { listProducts, parseProduct, parseProductSummaries } from "./products";

const summary = {
  id: "p1",
  name: "Biogesic",
  sku: "BIO-500",
  barcode: "4800001",
  price: 8.5,
  trackStock: true,
  trackExpiry: true,
  isActive: true,
};

const product = {
  ...summary,
  cost: 5.25,
  isTaxable: true,
  variants: [
    {
      id: "v1",
      name: "10s",
      sku: "BIO-500-10",
      barcode: null,
      price: 75,
      cost: 50,
      isActive: true,
    },
  ],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseProductSummaries", () => {
  it("parses product list rows", () => {
    expect(parseProductSummaries([summary])).toEqual([summary]);
  });

  it("rejects malformed rows", () => {
    expect(parseProductSummaries([{ id: "p1" }])).toBeNull();
  });
});

describe("parseProduct", () => {
  it("parses a product with variants", () => {
    expect(parseProduct(product)).toEqual(product);
  });
});

describe("listProducts", () => {
  it("requests search with credentials", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, [summary]));
    await expect(listProducts("bio", fetchImpl)).resolves.toEqual([summary]);
    expect(fetchImpl).toHaveBeenCalledWith("/api/products?q=bio", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });
});
