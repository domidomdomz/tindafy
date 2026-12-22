import {
  createIndexedDbOfflineSaleStore,
  createMemoryOfflineSaleStore,
  type OfflineSaleStore,
} from "./offline-queue";
import {
  createIndexedDbSnapshotCache,
  createMemorySnapshotCache,
  type SnapshotCache,
} from "./snapshot";

let saleStore: OfflineSaleStore | null = null;
let snapshotCache: SnapshotCache | null = null;

export function getOfflineSaleStore(): OfflineSaleStore {
  if (saleStore) return saleStore;
  saleStore =
    typeof indexedDB !== "undefined"
      ? createIndexedDbOfflineSaleStore()
      : createMemoryOfflineSaleStore();
  return saleStore;
}

export function getSnapshotCache(): SnapshotCache {
  if (snapshotCache) return snapshotCache;
  snapshotCache =
    typeof indexedDB !== "undefined"
      ? createIndexedDbSnapshotCache()
      : createMemorySnapshotCache();
  return snapshotCache;
}

/** Test-only: reset singletons between suites. */
export function resetOfflineRuntimeForTests(): void {
  saleStore = null;
  snapshotCache = null;
}

export function newClientSaleId(): string {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") {
    return crypto.randomUUID();
  }
  return "00000000-0000-4000-8000-000000000000";
}
