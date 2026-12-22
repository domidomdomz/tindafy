import {
  markSalePendingRetry,
  persistSyncResults,
  type OfflineSaleStore,
  type QueuedSale,
} from "./offline-queue";
import { toSyncSaleInput, type SyncSalesInput, type SyncSalesResponse } from "./sync";

export type SyncSalesFn = (input: SyncSalesInput) => Promise<SyncSalesResponse>;

export type FlushOfflineSalesOptions = {
  /** When set, only these sale ids are synced (after resetting Rejected → PendingSync). */
  saleIds?: readonly string[];
};

export type FlushOfflineSalesResult = {
  attempted: number;
  remaining: QueuedSale[];
  response: SyncSalesResponse | null;
};

export async function flushOfflineSales(
  store: OfflineSaleStore,
  sync: SyncSalesFn,
  options: FlushOfflineSalesOptions = {},
): Promise<FlushOfflineSalesResult> {
  const all = await store.getAll();
  const selected = options.saleIds
    ? all.filter((sale) => options.saleIds!.includes(sale.saleId))
    : all;

  if (selected.length === 0) {
    return { attempted: 0, remaining: all, response: null };
  }

  const payloadSales = selected.map((sale) => {
    const pending = markSalePendingRetry(sale);
    return pending;
  });

  await Promise.all(payloadSales.map((sale) => store.put(sale)));

  const response = await sync({
    sales: payloadSales.map(toSyncSaleInput),
  });

  const current = await store.getAll();
  const remaining = await persistSyncResults(store, current, response.results);
  return { attempted: payloadSales.length, remaining, response };
}
