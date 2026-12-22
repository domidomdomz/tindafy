import { PENDING_SALES_STORE, withOfflineStore } from "./offline-db";
import type { CompleteSaleLineInput, CompleteSalePaymentInput } from "./sales";

export type QueuedSaleStatus = "PendingSync" | "Rejected";

export type QueuedSale = {
  saleId: string;
  branchId: string;
  completedAt: string;
  customerId: string | null;
  lines: CompleteSaleLineInput[];
  payments: CompleteSalePaymentInput[];
  status: QueuedSaleStatus;
  lastErrorCode: string | null;
  lastErrorMessage: string | null;
  queuedAt: string;
};

export type SyncSaleResult = {
  saleId: string;
  outcome: string;
  errorCode: string | null;
  errorMessage: string | null;
};

export type OfflineSaleStore = {
  put(sale: QueuedSale): Promise<void>;
  get(saleId: string): Promise<QueuedSale | null>;
  getAll(): Promise<QueuedSale[]>;
  delete(saleId: string): Promise<void>;
};

export type CreateQueuedSaleInput = {
  saleId: string;
  branchId: string;
  completedAt: string;
  customerId?: string | null;
  lines: CompleteSaleLineInput[];
  payments: CompleteSalePaymentInput[];
  status?: QueuedSaleStatus;
  lastErrorCode?: string | null;
  lastErrorMessage?: string | null;
  queuedAt?: string;
};

export function createQueuedSale(input: CreateQueuedSaleInput): QueuedSale {
  return {
    saleId: input.saleId,
    branchId: input.branchId,
    completedAt: input.completedAt,
    customerId: input.customerId ?? null,
    lines: input.lines,
    payments: input.payments,
    status: input.status ?? "PendingSync",
    lastErrorCode: input.lastErrorCode ?? null,
    lastErrorMessage: input.lastErrorMessage ?? null,
    queuedAt: input.queuedAt ?? new Date().toISOString(),
  };
}

export function pendingSyncCount(sales: readonly QueuedSale[]): number {
  return sales.length;
}

export function applySyncResults(
  sales: readonly QueuedSale[],
  results: readonly SyncSaleResult[],
): { remaining: QueuedSale[]; removedIds: string[] } {
  const byId = new Map(sales.map((sale) => [sale.saleId, { ...sale }]));
  const removedIds: string[] = [];

  for (const result of results) {
    const existing = byId.get(result.saleId);
    if (!existing) continue;

    if (result.outcome === "Accepted" || result.outcome === "Duplicate") {
      byId.delete(result.saleId);
      removedIds.push(result.saleId);
      continue;
    }

    if (result.outcome === "Rejected") {
      byId.set(result.saleId, {
        ...existing,
        status: "Rejected",
        lastErrorCode: result.errorCode,
        lastErrorMessage: result.errorMessage,
      });
    }
  }

  return { remaining: [...byId.values()], removedIds };
}

export function createMemoryOfflineSaleStore(
  seed: readonly QueuedSale[] = [],
): OfflineSaleStore {
  const map = new Map<string, QueuedSale>(seed.map((sale) => [sale.saleId, { ...sale }]));

  return {
    async put(sale) {
      map.set(sale.saleId, { ...sale });
    },
    async get(saleId) {
      const found = map.get(saleId);
      return found ? { ...found } : null;
    },
    async getAll() {
      return [...map.values()].map((sale) => ({ ...sale }));
    },
    async delete(saleId) {
      map.delete(saleId);
    },
  };
}

export function createIndexedDbOfflineSaleStore(
  indexedDBImpl: IDBFactory = globalThis.indexedDB,
): OfflineSaleStore {
  return {
    async put(sale) {
      await withOfflineStore(indexedDBImpl, PENDING_SALES_STORE, "readwrite", (store) =>
        store.put(sale),
      );
    },
    async get(saleId) {
      const value = await withOfflineStore(
        indexedDBImpl,
        PENDING_SALES_STORE,
        "readonly",
        (store) => store.get(saleId),
      );
      return (value as QueuedSale | undefined) ?? null;
    },
    async getAll() {
      const values = await withOfflineStore(
        indexedDBImpl,
        PENDING_SALES_STORE,
        "readonly",
        (store) => store.getAll(),
      );
      return (values as QueuedSale[]) ?? [];
    },
    async delete(saleId) {
      await withOfflineStore(indexedDBImpl, PENDING_SALES_STORE, "readwrite", (store) =>
        store.delete(saleId),
      );
    },
  };
}

/** Persist applySyncResults against a store (delete removed, upsert remaining). */
export async function persistSyncResults(
  store: OfflineSaleStore,
  sales: readonly QueuedSale[],
  results: readonly SyncSaleResult[],
): Promise<QueuedSale[]> {
  const { remaining, removedIds } = applySyncResults(sales, results);
  await Promise.all(removedIds.map((id) => store.delete(id)));
  await Promise.all(remaining.map((sale) => store.put(sale)));
  return remaining;
}

export function markSalePendingRetry(sale: QueuedSale): QueuedSale {
  return {
    ...sale,
    status: "PendingSync",
    lastErrorCode: null,
    lastErrorMessage: null,
  };
}
