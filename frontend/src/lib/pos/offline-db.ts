export const OFFLINE_DB_NAME = "tindafy-offline";
export const OFFLINE_DB_VERSION = 1;
export const PENDING_SALES_STORE = "pending-sales";
export const POS_SNAPSHOTS_STORE = "pos-snapshots";

export function openOfflineDb(indexedDBImpl: IDBFactory): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDBImpl.open(OFFLINE_DB_NAME, OFFLINE_DB_VERSION);
    request.onerror = () => reject(request.error ?? new Error("Failed to open IndexedDB"));
    request.onupgradeneeded = () => {
      const db = request.result;
      if (!db.objectStoreNames.contains(PENDING_SALES_STORE)) {
        db.createObjectStore(PENDING_SALES_STORE, { keyPath: "saleId" });
      }
      if (!db.objectStoreNames.contains(POS_SNAPSHOTS_STORE)) {
        db.createObjectStore(POS_SNAPSHOTS_STORE, { keyPath: "branchId" });
      }
    };
    request.onsuccess = () => resolve(request.result);
  });
}

export function idbRequest<T>(request: IDBRequest<T>): Promise<T> {
  return new Promise((resolve, reject) => {
    request.onerror = () => reject(request.error ?? new Error("IndexedDB request failed"));
    request.onsuccess = () => resolve(request.result);
  });
}

export async function withOfflineStore<T>(
  indexedDBImpl: IDBFactory,
  storeName: string,
  mode: IDBTransactionMode,
  run: (store: IDBObjectStore) => IDBRequest<T>,
): Promise<T> {
  const db = await openOfflineDb(indexedDBImpl);
  try {
    const tx = db.transaction(storeName, mode);
    return await idbRequest(run(tx.objectStore(storeName)));
  } finally {
    db.close();
  }
}
