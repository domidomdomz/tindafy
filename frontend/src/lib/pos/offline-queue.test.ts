import { describe, expect, it } from "vitest";
import {
  applySyncResults,
  createMemoryOfflineSaleStore,
  createQueuedSale,
  pendingSyncCount,
  type QueuedSale,
  type SyncSaleResult,
} from "./offline-queue";

const baseSale = {
  branchId: "b1",
  completedAt: "2026-12-22T01:00:00Z",
  lines: [{ productId: "p1", productVariantId: null, quantity: 1, lotId: null }],
  payments: [{ method: "Cash", amount: 50 }],
};

function queued(overrides: Partial<QueuedSale> & { saleId: string }): QueuedSale {
  return createQueuedSale({
    ...baseSale,
    ...overrides,
  });
}

describe("createQueuedSale", () => {
  it("creates a PendingSync sale with queuedAt", () => {
    const sale = createQueuedSale({
      saleId: "11111111-1111-4111-8111-111111111111",
      ...baseSale,
    });
    expect(sale.status).toBe("PendingSync");
    expect(sale.lastErrorCode).toBeNull();
    expect(sale.lastErrorMessage).toBeNull();
    expect(sale.queuedAt.length).toBeGreaterThan(0);
  });
});

describe("memory offline sale store", () => {
  it("enqueues, lists, and discards sales", async () => {
    const store = createMemoryOfflineSaleStore();
    const a = queued({ saleId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa" });
    const b = queued({ saleId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb" });

    await store.put(a);
    await store.put(b);

    const all = await store.getAll();
    expect(all.map((s) => s.saleId).sort()).toEqual([a.saleId, b.saleId].sort());
    expect(await store.get(a.saleId)).toEqual(a);

    await store.delete(a.saleId);
    expect(await store.get(a.saleId)).toBeNull();
    expect(await store.getAll()).toEqual([b]);
  });

  it("replaces an existing sale by saleId", async () => {
    const store = createMemoryOfflineSaleStore();
    const saleId = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";
    await store.put(queued({ saleId }));
    const rejected = queued({
      saleId,
      status: "Rejected",
      lastErrorCode: "insufficient_stock",
      lastErrorMessage: "Not enough stock",
    });
    await store.put(rejected);
    expect(await store.get(saleId)).toEqual(rejected);
    expect(await store.getAll()).toHaveLength(1);
  });
});

describe("pendingSyncCount", () => {
  it("counts PendingSync and Rejected sales that still need attention", () => {
    const sales = [
      queued({ saleId: "1", status: "PendingSync" }),
      queued({
        saleId: "2",
        status: "Rejected",
        lastErrorCode: "x",
        lastErrorMessage: "y",
      }),
      queued({ saleId: "3", status: "PendingSync" }),
    ];
    expect(pendingSyncCount(sales)).toBe(3);
  });
});

describe("applySyncResults", () => {
  it("removes Accepted and Duplicate sales; keeps Rejected with error details", () => {
    const pending = [
      queued({ saleId: "acc" }),
      queued({ saleId: "dup" }),
      queued({ saleId: "rej" }),
      queued({ saleId: "untouched" }),
    ];
    const results: SyncSaleResult[] = [
      { saleId: "acc", outcome: "Accepted", errorCode: null, errorMessage: null },
      { saleId: "dup", outcome: "Duplicate", errorCode: null, errorMessage: null },
      {
        saleId: "rej",
        outcome: "Rejected",
        errorCode: "insufficient_stock",
        errorMessage: "Not enough on-hand",
      },
    ];

    const { remaining, removedIds } = applySyncResults(pending, results);

    expect(removedIds.sort()).toEqual(["acc", "dup"].sort());
    expect(remaining).toHaveLength(2);
    const rejected = remaining.find((s) => s.saleId === "rej");
    expect(rejected?.status).toBe("Rejected");
    expect(rejected?.lastErrorCode).toBe("insufficient_stock");
    expect(rejected?.lastErrorMessage).toBe("Not enough on-hand");
    expect(remaining.find((s) => s.saleId === "untouched")?.status).toBe("PendingSync");
  });

  it("re-marks a previously rejected sale as PendingSync is not done by apply — Rejected stays Rejected", () => {
    const pending = [
      queued({
        saleId: "rej",
        status: "Rejected",
        lastErrorCode: "old",
        lastErrorMessage: "old msg",
      }),
    ];
    const { remaining } = applySyncResults(pending, [
      {
        saleId: "rej",
        outcome: "Rejected",
        errorCode: "unknown_product",
        errorMessage: "Product missing",
      },
    ]);
    expect(remaining[0]?.lastErrorCode).toBe("unknown_product");
    expect(remaining[0]?.status).toBe("Rejected");
  });
});
