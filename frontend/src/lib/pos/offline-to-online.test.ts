/**
 * Task 4.5 — Flow C integration verification (unit/integration).
 * Playwright offline emulation is deferred to Phase 6.
 *
 * Covers: cache snapshot → queue offline sale → reconnect flush via
 * POST /api/sales/sync → accept clears queue; reject stays for retry;
 * duplicate SaleId is idempotent (removed, no re-queue).
 */
import { describe, expect, it, vi } from "vitest";
import { flushOfflineSales } from "./flush-queue";
import {
  createMemoryOfflineSaleStore,
  createQueuedSale,
  pendingSyncCount,
  type QueuedSale,
} from "./offline-queue";
import { getOnlineStatus, subscribeOnlineStatus } from "./online";
import {
  createMemorySnapshotCache,
  fetchPosSnapshot,
  productSummariesFromSnapshot,
} from "./snapshot";
import { syncSales, type SyncSalesResponse } from "./sync";

const branchId = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
const productId = "pppppppp-pppp-4ppp-8ppp-pppppppppppp";
const acceptSaleId = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const rejectSaleId = "cccccccc-cccc-4ccc-8ccc-cccccccccccc";

const snapshotBody = {
  branchId,
  snapshotAt: "2026-12-22T02:00:00Z",
  snapshotVersion: "v1-20261222",
  products: [
    {
      id: productId,
      name: "Biogesic",
      sku: "BIO-500",
      barcode: "4800001",
      price: 50,
      trackStock: true,
      trackExpiry: false,
      isTaxable: false,
      isActive: true,
      variants: [],
    },
  ],
  stock: [{ productId, productVariantId: null, quantityOnHand: 10 }],
  lots: [],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

function acceptedSaleBody(saleId: string, completedAt: string, amount: number) {
  return {
    id: saleId,
    branchId,
    cashierUserId: "uuuuuuuu-uuuu-4uuu-8uuu-uuuuuuuuuuuu",
    customerId: null,
    status: "Completed",
    subtotal: amount,
    taxTotal: 0,
    grandTotal: amount,
    taxLabel: "VAT",
    taxPercent: 0,
    completedAt,
    lines: [
      {
        id: "llllllll-llll-4lll-8lll-llllllllllll",
        lineNumber: 1,
        productId,
        productVariantId: null,
        productName: "Biogesic",
        sku: "BIO-500",
        quantity: 1,
        unitPrice: amount,
        isTaxable: false,
        lineSubtotal: amount,
        taxAmount: 0,
        lineTotal: amount,
      },
    ],
    payments: [{ id: "yyyyyyyy-yyyy-4yyy-8yyy-yyyyyyyyyyyy", method: "Cash", amount }],
  };
}

function acceptResponse(saleId: string, completedAt: string, amount = 50): SyncSalesResponse {
  return {
    batchId: "11111111-1111-4111-8111-111111111111",
    requestedCount: 1,
    acceptedCount: 1,
    duplicateCount: 0,
    rejectedCount: 0,
    results: [
      {
        saleId,
        outcome: "Accepted",
        errorCode: null,
        errorMessage: null,
        sale: acceptedSaleBody(saleId, completedAt, amount),
      },
    ],
  };
}

function rejectResponse(saleId: string): SyncSalesResponse {
  return {
    batchId: "22222222-2222-4222-8222-222222222222",
    requestedCount: 1,
    acceptedCount: 0,
    duplicateCount: 0,
    rejectedCount: 1,
    results: [
      {
        saleId,
        outcome: "Rejected",
        errorCode: "stock.insufficient",
        errorMessage: "Not enough on-hand",
        sale: null,
      },
    ],
  };
}

function duplicateResponse(saleId: string, completedAt: string): SyncSalesResponse {
  return {
    batchId: "33333333-3333-4333-8333-333333333333",
    requestedCount: 1,
    acceptedCount: 0,
    duplicateCount: 1,
    rejectedCount: 0,
    results: [
      {
        saleId,
        outcome: "Duplicate",
        errorCode: null,
        errorMessage: null,
        sale: acceptedSaleBody(saleId, completedAt, 50),
      },
    ],
  };
}

function queueOfflineSale(overrides: Partial<QueuedSale> & { saleId: string }): QueuedSale {
  return createQueuedSale({
    branchId,
    completedAt: "2026-12-22T01:00:00Z",
    lines: [{ productId, productVariantId: null, quantity: 1, lotId: null }],
    payments: [{ method: "Cash", amount: 50 }],
    ...overrides,
  });
}

describe("Flow C offline→online sync (integration)", () => {
  it("caches a branch snapshot, then queues an offline sale from that catalog", async () => {
    const cache = createMemorySnapshotCache();
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, snapshotBody));

    const snapshot = await fetchPosSnapshot(fetchImpl);
    await cache.put(snapshot);
    const cached = await cache.get(branchId);
    expect(cached?.snapshotVersion).toBe("v1-20261222");

    const catalog = productSummariesFromSnapshot(cached!);
    expect(catalog.map((p) => p.id)).toEqual([productId]);

    const store = createMemoryOfflineSaleStore();
    const sale = queueOfflineSale({ saleId: acceptSaleId });
    await store.put(sale);

    expect(await store.getAll()).toHaveLength(1);
    expect(pendingSyncCount(await store.getAll())).toBe(1);
    expect((await store.get(acceptSaleId))?.status).toBe("PendingSync");
  });

  it("on reconnect, flushes the queue through syncSales and clears accepted sales", async () => {
    const store = createMemoryOfflineSaleStore([queueOfflineSale({ saleId: acceptSaleId })]);
    const completedAt = "2026-12-22T01:00:00Z";
    const fetchImpl = vi
      .fn()
      .mockResolvedValue(jsonResponse(200, acceptResponse(acceptSaleId, completedAt)));

    // Simulate going from offline → online, then flushing (provider does this on "online").
    const navigatorLike = { onLine: false };
    expect(getOnlineStatus(navigatorLike)).toBe(false);
    navigatorLike.onLine = true;
    expect(getOnlineStatus(navigatorLike)).toBe(true);

    const result = await flushOfflineSales(store, (input) => syncSales(input, fetchImpl));

    expect(fetchImpl).toHaveBeenCalledWith(
      "/api/sales/sync",
      expect.objectContaining({ method: "POST", credentials: "include" }),
    );
    const posted = JSON.parse(String(fetchImpl.mock.calls[0]?.[1]?.body)) as {
      sales: Array<{ saleId: string; completedAt: string; lines: unknown[]; payments: unknown[] }>;
    };
    expect(posted.sales).toHaveLength(1);
    expect(posted.sales[0]?.saleId).toBe(acceptSaleId);
    expect(posted.sales[0]?.completedAt).toBe(completedAt);
    expect(posted.sales[0]?.lines).toEqual([
      { productId, productVariantId: null, quantity: 1, lotId: null },
    ]);

    expect(result.attempted).toBe(1);
    expect(result.response?.acceptedCount).toBe(1);
    expect(result.response?.results[0]?.sale?.grandTotal).toBe(50);
    expect(await store.getAll()).toEqual([]);
    expect(pendingSyncCount(result.remaining)).toBe(0);
  });

  it("keeps rejected sales local after reconnect so the cashier can fix/retry", async () => {
    const store = createMemoryOfflineSaleStore([queueOfflineSale({ saleId: rejectSaleId })]);
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, rejectResponse(rejectSaleId)));

    const result = await flushOfflineSales(store, (input) => syncSales(input, fetchImpl));

    expect(result.response?.rejectedCount).toBe(1);
    expect(result.remaining).toHaveLength(1);
    expect(result.remaining[0]).toMatchObject({
      saleId: rejectSaleId,
      status: "Rejected",
      lastErrorCode: "stock.insufficient",
      lastErrorMessage: "Not enough on-hand",
    });
    expect(await store.get(rejectSaleId)).not.toBeNull();
    expect(pendingSyncCount(result.remaining)).toBe(1);
  });

  it("retry after reject: second flush accepts and clears the queue", async () => {
    const store = createMemoryOfflineSaleStore([
      queueOfflineSale({
        saleId: rejectSaleId,
        status: "Rejected",
        lastErrorCode: "stock.insufficient",
        lastErrorMessage: "Not enough on-hand",
      }),
    ]);
    const completedAt = "2026-12-22T01:00:00Z";
    const fetchImpl = vi
      .fn()
      .mockResolvedValue(jsonResponse(200, acceptResponse(rejectSaleId, completedAt)));

    const result = await flushOfflineSales(store, (input) => syncSales(input, fetchImpl), {
      saleIds: [rejectSaleId],
    });

    expect(fetchImpl).toHaveBeenCalledTimes(1);
    const posted = JSON.parse(String(fetchImpl.mock.calls[0]?.[1]?.body)) as {
      sales: Array<{ saleId: string }>;
    };
    expect(posted.sales[0]?.saleId).toBe(rejectSaleId);
    expect(result.remaining).toEqual([]);
    expect(await store.get(rejectSaleId)).toBeNull();
  });

  it("treats Duplicate as already synced: sale leaves the local queue", async () => {
    const completedAt = "2026-12-22T01:00:00Z";
    const store = createMemoryOfflineSaleStore([
      queueOfflineSale({ saleId: acceptSaleId, completedAt }),
    ]);
    const fetchImpl = vi
      .fn()
      .mockResolvedValue(jsonResponse(200, duplicateResponse(acceptSaleId, completedAt)));

    const result = await flushOfflineSales(store, (input) => syncSales(input, fetchImpl));

    expect(result.response?.duplicateCount).toBe(1);
    expect(result.remaining).toEqual([]);
    expect(await store.get(acceptSaleId)).toBeNull();
  });

  it("mixed batch: accepted leaves the queue; rejected stays for fix/retry", async () => {
    const store = createMemoryOfflineSaleStore([
      queueOfflineSale({ saleId: acceptSaleId }),
      queueOfflineSale({ saleId: rejectSaleId, payments: [{ method: "Cash", amount: 50 }] }),
    ]);
    const mixed: SyncSalesResponse = {
      batchId: "44444444-4444-4444-8444-444444444444",
      requestedCount: 2,
      acceptedCount: 1,
      duplicateCount: 0,
      rejectedCount: 1,
      results: [
        {
          saleId: acceptSaleId,
          outcome: "Accepted",
          errorCode: null,
          errorMessage: null,
          sale: acceptedSaleBody(acceptSaleId, "2026-12-22T01:00:00Z", 50),
        },
        {
          saleId: rejectSaleId,
          outcome: "Rejected",
          errorCode: "stock.insufficient",
          errorMessage: "Not enough on-hand",
          sale: null,
        },
      ],
    };
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, mixed));

    const result = await flushOfflineSales(store, (input) => syncSales(input, fetchImpl));

    expect(result.attempted).toBe(2);
    expect(await store.get(acceptSaleId)).toBeNull();
    expect(await store.get(rejectSaleId)).toMatchObject({ status: "Rejected" });
    expect(pendingSyncCount(result.remaining)).toBe(1);
  });

  it("subscribing to online status notifies reconnect so a flush can run", () => {
    const target = {
      listeners: new Map<string, Set<() => void>>(),
      addEventListener(type: string, listener: () => void) {
        const set = this.listeners.get(type) ?? new Set();
        set.add(listener);
        this.listeners.set(type, set);
      },
      removeEventListener(type: string, listener: () => void) {
        this.listeners.get(type)?.delete(listener);
      },
    };
    const navigatorLike = { onLine: false };
    const seen: boolean[] = [];

    const unsubscribe = subscribeOnlineStatus((online) => seen.push(online), {
      target: target as unknown as Window,
      navigator: navigatorLike,
    });
    expect(seen).toEqual([false]);

    for (const listener of target.listeners.get("online") ?? []) listener();
    expect(seen).toEqual([false, true]);

    unsubscribe();
  });
});
