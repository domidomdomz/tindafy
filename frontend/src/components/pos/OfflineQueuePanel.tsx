"use client";

import { buttonClass, primaryButtonClass } from "@/components/inventory/ui";
import { formatMoney } from "@/lib/money";
import type { QueuedSale } from "@/lib/pos/offline-queue";

function paymentTotal(sale: QueuedSale): number {
  return sale.payments.reduce((sum, payment) => sum + payment.amount, 0);
}

function statusLabel(sale: QueuedSale): string {
  if (sale.status === "Rejected") return "Rejected — fix or discard";
  return "Pending sync";
}

export function OfflineQueuePanel({
  sales,
  currencyCode,
  busy,
  syncError,
  onRetryAll,
  onRetryOne,
  onDiscard,
}: {
  sales: QueuedSale[];
  currencyCode: string;
  busy: boolean;
  syncError: string | null;
  onRetryAll: () => void;
  onRetryOne: (saleId: string) => void;
  onDiscard: (saleId: string) => void;
}) {
  if (sales.length === 0) return null;

  return (
    <section
      aria-labelledby="offline-queue-title"
      className="mt-4 border border-line bg-panel p-3"
      data-testid="offline-queue-panel"
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div>
          <h2 id="offline-queue-title" className="text-base font-semibold tracking-tight">
            Offline queue
          </h2>
          <p className="mt-0.5 text-xs text-muted">
            {sales.length} sale{sales.length === 1 ? "" : "s"} waiting to sync. Rejected sales stay
            here until you retry or discard.
          </p>
        </div>
        <button
          type="button"
          className={primaryButtonClass}
          disabled={busy}
          onClick={onRetryAll}
        >
          {busy ? "Syncing…" : "Retry all"}
        </button>
      </div>

      {syncError ? <p className="mt-3 text-sm text-danger">{syncError}</p> : null}

      <ul className="mt-3 divide-y divide-line border border-line">
        {sales.map((sale) => (
          <li key={sale.saleId} className="px-3 py-3 text-sm">
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0">
                <p className="font-medium">{statusLabel(sale)}</p>
                <p className="mt-0.5 truncate font-mono text-xs text-muted">{sale.saleId}</p>
                <p className="mt-1 text-xs text-muted">
                  {new Date(sale.completedAt).toLocaleString()} ·{" "}
                  {formatMoney(paymentTotal(sale), currencyCode)}
                </p>
                {sale.lastErrorMessage ? (
                  <p className="mt-1 text-xs text-danger">{sale.lastErrorMessage}</p>
                ) : null}
              </div>
              <div className="flex shrink-0 flex-col gap-2">
                <button
                  type="button"
                  className={buttonClass}
                  disabled={busy}
                  onClick={() => onRetryOne(sale.saleId)}
                >
                  Retry
                </button>
                <button
                  type="button"
                  className={buttonClass}
                  disabled={busy}
                  onClick={() => onDiscard(sale.saleId)}
                >
                  Discard
                </button>
              </div>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}

export function PendingSyncBadge({ count }: { count: number }) {
  if (count <= 0) return null;
  return (
    <span
      className="absolute -right-1 -top-1 flex h-4 min-w-4 items-center justify-center rounded-sm bg-danger px-1 text-[10px] font-semibold text-white"
      aria-label={`${count} pending sync`}
      data-testid="pending-sync-badge"
    >
      {count > 99 ? "99+" : count}
    </span>
  );
}
