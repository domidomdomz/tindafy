import { describe, expect, it, vi } from "vitest";
import {
  createMemorySnapshotCache,
  fetchPosSnapshot,
  parsePosSnapshot,
  productSummariesFromSnapshot,
} from "./snapshot";

const snapshotBody = {
  branchId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
  snapshotAt: "2026-12-22T02:00:00Z",
  snapshotVersion: "v1-20261222",
  products: [
    {
      id: "pppppppp-pppp-4ppp-8ppp-pppppppppppp",
      name: "Biogesic",
      sku: "BIO-500",
      barcode: "4800001",
      price: 10,
      trackStock: true,
      trackExpiry: false,
      isTaxable: true,
      isActive: true,
      variants: [],
    },
    {
      id: "qqqqqqqq-qqqq-4qqq-8qqq-qqqqqqqqqqqq",
      name: "Inactive",
      sku: "OFF",
      barcode: null,
      price: 1,
      trackStock: false,
      trackExpiry: false,
      isTaxable: false,
      isActive: false,
      variants: [],
    },
  ],
  stock: [
    {
      productId: "pppppppp-pppp-4ppp-8ppp-pppppppppppp",
      productVariantId: null,
      quantityOnHand: 12,
    },
  ],
  lots: [],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parsePosSnapshot", () => {
  it("parses a branch snapshot", () => {
    const parsed = parsePosSnapshot(snapshotBody);
    expect(parsed?.branchId).toBe(snapshotBody.branchId);
    expect(parsed?.snapshotVersion).toBe("v1-20261222");
    expect(parsed?.products).toHaveLength(2);
    expect(parsed?.stock[0]?.quantityOnHand).toBe(12);
  });

  it("rejects invalid shapes", () => {
    expect(parsePosSnapshot({})).toBeNull();
  });
});

describe("productSummariesFromSnapshot", () => {
  it("maps active products to catalog summaries for offline search", () => {
    const snapshot = parsePosSnapshot(snapshotBody)!;
    const rows = productSummariesFromSnapshot(snapshot);
    expect(rows).toHaveLength(1);
    expect(rows[0]).toMatchObject({
      id: snapshotBody.products[0]!.id,
      name: "Biogesic",
      sku: "BIO-500",
      price: 10,
      isActive: true,
    });
  });
});

describe("fetchPosSnapshot", () => {
  it("GETs /api/pos/snapshot", async () => {
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, snapshotBody));
    const snapshot = await fetchPosSnapshot(fetchImpl);
    expect(fetchImpl).toHaveBeenCalledWith(
      "/api/pos/snapshot",
      expect.objectContaining({ method: "GET", credentials: "include" }),
    );
    expect(snapshot.snapshotVersion).toBe("v1-20261222");
  });
});

describe("memory snapshot cache", () => {
  it("stores and loads a snapshot by branch", async () => {
    const cache = createMemorySnapshotCache();
    const snapshot = parsePosSnapshot(snapshotBody)!;
    await cache.put(snapshot);
    expect(await cache.get(snapshot.branchId)).toEqual(snapshot);
    expect(await cache.get("missing")).toBeNull();
  });
});
