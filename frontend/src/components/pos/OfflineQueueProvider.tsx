"use client";

import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { flushOfflineSales } from "@/lib/pos/flush-queue";
import {
  createQueuedSale,
  pendingSyncCount,
  type QueuedSale,
} from "@/lib/pos/offline-queue";
import { getOfflineSaleStore } from "@/lib/pos/offline-runtime";
import { getOnlineStatus, subscribeOnlineStatus } from "@/lib/pos/online";
import type { CompleteSaleLineInput, CompleteSalePaymentInput } from "@/lib/pos/sales";
import { syncSales } from "@/lib/pos/sync";

export type OfflineQueueValue = {
  online: boolean;
  sales: QueuedSale[];
  pendingCount: number;
  busy: boolean;
  syncError: string | null;
  refresh: () => Promise<void>;
  enqueueSale: (input: {
    saleId: string;
    branchId: string;
    completedAt?: string;
    customerId?: string | null;
    lines: CompleteSaleLineInput[];
    payments: CompleteSalePaymentInput[];
  }) => Promise<QueuedSale>;
  discardSale: (saleId: string) => Promise<void>;
  retryAll: () => Promise<void>;
  retryOne: (saleId: string) => Promise<void>;
};

const OfflineQueueContext = createContext<OfflineQueueValue | null>(null);

export function OfflineQueueProvider({ children }: { children: React.ReactNode }) {
  const [online, setOnline] = useState(() => getOnlineStatus());
  const [sales, setSales] = useState<QueuedSale[]>([]);
  const [busy, setBusy] = useState(false);
  const [syncError, setSyncError] = useState<string | null>(null);
  const flushInFlight = useRef(false);

  const refresh = useCallback(async () => {
    const store = getOfflineSaleStore();
    setSales(await store.getAll());
  }, []);

  const runFlush = useCallback(
    async (saleIds?: readonly string[]) => {
      if (flushInFlight.current) return;
      flushInFlight.current = true;
      setBusy(true);
      setSyncError(null);
      try {
        const store = getOfflineSaleStore();
        const queued = await store.getAll();
        const targets = saleIds
          ? queued.filter((sale) => saleIds.includes(sale.saleId))
          : queued;
        if (targets.length === 0) {
          setSales(queued);
          return;
        }
        const result = await flushOfflineSales(store, syncSales, saleIds ? { saleIds } : {});
        setSales(result.remaining);
      } catch (caught) {
        setSyncError(errorMessage(caught));
        await refresh();
      } finally {
        flushInFlight.current = false;
        setBusy(false);
      }
    },
    [refresh],
  );

  useEffect(() => {
    let cancelled = false;
    void (async () => {
      await refresh();
      if (!cancelled && getOnlineStatus()) {
        await runFlush();
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [refresh, runFlush]);

  useEffect(() => {
    return subscribeOnlineStatus((next) => {
      setOnline(next);
      if (next) void runFlush();
    });
  }, [runFlush]);

  const enqueueSale = useCallback<OfflineQueueValue["enqueueSale"]>(
    async (input) => {
      const queued = createQueuedSale({
        saleId: input.saleId,
        branchId: input.branchId,
        completedAt: input.completedAt ?? new Date().toISOString(),
        customerId: input.customerId,
        lines: input.lines,
        payments: input.payments,
      });
      await getOfflineSaleStore().put(queued);
      await refresh();
      return queued;
    },
    [refresh],
  );

  const discardSale = useCallback(
    async (saleId: string) => {
      await getOfflineSaleStore().delete(saleId);
      await refresh();
    },
    [refresh],
  );

  const value = useMemo<OfflineQueueValue>(
    () => ({
      online,
      sales,
      pendingCount: pendingSyncCount(sales),
      busy,
      syncError,
      refresh,
      enqueueSale,
      discardSale,
      retryAll: () => runFlush(),
      retryOne: (saleId) => runFlush([saleId]),
    }),
    [online, sales, busy, syncError, refresh, enqueueSale, discardSale, runFlush],
  );

  return (
    <OfflineQueueContext.Provider value={value}>{children}</OfflineQueueContext.Provider>
  );
}

export function useOfflineQueue(): OfflineQueueValue {
  const value = useContext(OfflineQueueContext);
  if (!value) {
    throw new Error("useOfflineQueue requires OfflineQueueProvider.");
  }
  return value;
}

export function useOptionalOfflineQueue(): OfflineQueueValue | null {
  return useContext(OfflineQueueContext);
}
