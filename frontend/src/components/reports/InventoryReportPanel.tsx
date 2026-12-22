"use client";

import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { getInventoryReport, type InventoryReport } from "@/lib/reports/client";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  SectionCard,
  buttonClass,
  primaryButtonClass,
} from "@/components/inventory/ui";

type Tab = "onHand" | "lowStock" | "nearExpiry" | "openPos";

export function InventoryReportPanel() {
  const { session } = useWorkspace();
  const [scopeBranch, setScopeBranch] = useState(Boolean(session.branchId));
  const [tab, setTab] = useState<Tab>("lowStock");
  const [report, setReport] = useState<InventoryReport | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      setError(null);
      getInventoryReport(scopeBranch ? session.branchId : null)
        .then((rows) => {
          if (!cancelled) setReport(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) {
            setReport(null);
            setError(errorMessage(caught));
          }
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [scopeBranch, session.branchId]);

  return (
    <SectionCard
      title="Inventory"
      body="On-hand, low-stock, near-expiry FEFO, and open purchase orders. Optional branch filter or all-branch rollup."
    >
      <label className="mt-4 flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={scopeBranch}
          disabled={!session.branchId}
          onChange={(event) => setScopeBranch(event.target.checked)}
        />
        Limit to selected branch
      </label>

      <div className="mt-3 flex flex-wrap gap-2 text-sm">
        {(
          [
            ["onHand", "On hand"],
            ["lowStock", "Low stock"],
            ["nearExpiry", "Near expiry"],
            ["openPos", "Open POs"],
          ] as const
        ).map(([id, label]) => (
          <button
            key={id}
            type="button"
            className={tab === id ? primaryButtonClass : buttonClass}
            onClick={() => setTab(id)}
          >
            {label}
          </button>
        ))}
      </div>

      {loading ? <EmptyState>Loading inventory…</EmptyState> : null}
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}

      {report && tab === "onHand" ? (
        <Rows
          empty="No stock rows."
          items={report.onHand.map((row) => ({
            key: row.stockItemId,
            title: row.productName,
            meta: `${row.sku} · qty ${row.quantityOnHand}`,
          }))}
        />
      ) : null}

      {report && tab === "lowStock" ? (
        <Rows
          empty="No low-stock alerts."
          items={report.lowStock.map((row) => ({
            key: `${row.productId}:${row.productVariantId ?? ""}:${row.branchId}`,
            title: row.productName,
            meta: `${row.sku} · ${row.quantityOnHand} ≤ ${row.threshold}`,
          }))}
        />
      ) : null}

      {report && tab === "nearExpiry" ? (
        <Rows
          empty="No near-expiry lots."
          items={report.nearExpiry.map((row) => ({
            key: row.lotId,
            title: row.productName,
            meta: `${row.lotCode} · exp ${row.expiryDate} · qty ${row.quantity}`,
          }))}
        />
      ) : null}

      {report && tab === "openPos" ? (
        <Rows
          empty="No open purchase orders."
          items={report.openPurchaseOrders.map((row) => ({
            key: row.id,
            title: row.number,
            meta: `${row.supplierName} · ${row.status}`,
          }))}
        />
      ) : null}
    </SectionCard>
  );
}

function Rows({
  empty,
  items,
}: {
  empty: string;
  items: { key: string; title: string; meta: string }[];
}) {
  if (items.length === 0) {
    return <EmptyState>{empty}</EmptyState>;
  }
  return (
    <ul className="mt-4 divide-y divide-line border border-line">
      {items.map((item) => (
        <li key={item.key} className="px-3 py-2 text-sm">
          <p className="font-medium">{item.title}</p>
          <p className="text-xs text-muted">{item.meta}</p>
        </li>
      ))}
    </ul>
  );
}
