import { describe, expect, it, vi } from "vitest";
import {
  createMemoryOfflineSaleStore,
  createQueuedSale,
  type QueuedSale,
} from "./offline-queue";
import { flushOfflineSales } from "./flush-queue";
import type { SyncSalesResponse } from "./sync";

function sale(saleId: string, overrides: Partial<QueuedSale> = {}): QueuedSale {
  return createQueuedSale({
    saleId,
    branchId: "b1",
    completedAt: "2026-12-22T01:00:00Z",
    lines: [{ productId: "p1", quantity: 1 }],
    payments: [{ method: "Cash", amount: 10 }],
    ...overrides,
  });
}

describe("flushOfflineSales", () => {
  it("no-ops when the queue is empty", async () => {
    const store = createMemoryOfflineSaleStore();
    const sync = vi.fn();
    const result = await flushOfflineSales(store, sync);
    expect(sync).not.toHaveBeenCalled();
    expect(result).toEqual({
      attempted: 0,
      remaining: [],
      response: null,
    });
  });

  it("syncs pending sales and persists accept/reject outcomes", async () => {
    const store = createMemoryOfflineSaleStore([
      sale("acc"),
      sale("rej"),
    ]);
    const response: SyncSalesResponse = {
      batchId: "batch-1",
      requestedCount: 2,
      acceptedCount: 1,
      duplicateCount: 0,
      rejectedCount: 1,
      results: [
        {
          saleId: "acc",
          outcome: "Accepted",
          errorCode: null,
          errorMessage: null,
          sale: null,
        },
        {
          saleId: "rej",
          outcome: "Rejected",
          errorCode: "insufficient_stock",
          errorMessage: "Short stock",
          sale: null,
        },
      ],
    };
    const sync = vi.fn().mockResolvedValue(response);

    const result = await flushOfflineSales(store, sync);

    expect(sync).toHaveBeenCalledTimes(1);
    expect(result.attempted).toBe(2);
    expect(result.remaining).toHaveLength(1);
    expect(result.remaining[0]?.saleId).toBe("rej");
    expect(result.remaining[0]?.status).toBe("Rejected");
    expect(await store.get("acc")).toBeNull();
    expect(await store.get("rej")).toMatchObject({
      status: "Rejected",
      lastErrorCode: "insufficient_stock",
    });
  });

  it("can flush a single sale for retry", async () => {
    const store = createMemoryOfflineSaleStore([
      sale("keep"),
      sale("retry", {
        status: "Rejected",
        lastErrorCode: "x",
        lastErrorMessage: "y",
      }),
    ]);
    const sync = vi.fn().mockResolvedValue({
      batchId: "batch-2",
      requestedCount: 1,
      acceptedCount: 1,
      duplicateCount: 0,
      rejectedCount: 0,
      results: [
        {
          saleId: "retry",
          outcome: "Accepted",
          errorCode: null,
          errorMessage: null,
          sale: null,
        },
      ],
    } satisfies SyncSalesResponse);

    const result = await flushOfflineSales(store, sync, { saleIds: ["retry"] });
    expect(sync.mock.calls[0]?.[0]?.sales).toHaveLength(1);
    expect(sync.mock.calls[0]?.[0]?.sales[0]?.saleId).toBe("retry");
    expect(result.remaining.map((s) => s.saleId)).toEqual(["keep"]);
  });
});
