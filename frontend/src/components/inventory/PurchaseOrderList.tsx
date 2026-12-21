"use client";

import Link from "next/link";
import { useEffect, useMemo, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { isOpenPoStatus } from "@/lib/inventory/alerts";
import {
  listPurchaseOrders,
  type PurchaseOrderSummary,
} from "@/lib/inventory/purchase-orders";
import { listSuppliers, type Supplier } from "@/lib/inventory/suppliers";
import { useWorkspace } from "@/components/shell/workspace";
import { EmptyState, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

type Filter = "open" | "all" | "Draft" | "Ordered" | "PartiallyReceived" | "Received" | "Cancelled";

export function PurchaseOrderList() {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [filter, setFilter] = useState<Filter>("open");
  const [items, setItems] = useState<PurchaseOrderSummary[]>([]);
  const [suppliers, setSuppliers] = useState<Map<string, Supplier>>(new Map());
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    Promise.all([listPurchaseOrders(), listSuppliers()])
      .then(([rows, supplierRows]) => {
        if (cancelled) return;
        setError(null);
        setItems(rows);
        setSuppliers(new Map(supplierRows.map((supplier) => [supplier.id, supplier])));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setError(errorMessage(caught));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const visible = useMemo(() => {
    if (filter === "all") return items;
    if (filter === "open") return items.filter((item) => isOpenPoStatus(item.status));
    return items.filter((item) => item.status === filter);
  }, [filter, items]);

  return (
    <SectionCard
      title="Purchase orders"
      body="Draft → order → receive goods into the destination branch. Purchasing is online-only."
    >
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/more" className={buttonClass}>
          More
        </Link>
        <Link href="/app/stock" className={buttonClass}>
          Stock alerts
        </Link>
        {canMutate ? (
          <Link href="/app/more/purchase-orders/new" className={primaryButtonClass}>
            New PO
          </Link>
        ) : null}
      </div>
      <div className="mt-4">
        <label htmlFor="po-filter" className="mb-1 block text-sm font-medium">
          Filter
        </label>
        <select
          id="po-filter"
          className={controlClass}
          value={filter}
          onChange={(event) => setFilter(event.target.value as Filter)}
        >
          <option value="open">Open (Ordered / Partial)</option>
          <option value="all">All</option>
          <option value="Draft">Draft</option>
          <option value="Ordered">Ordered</option>
          <option value="PartiallyReceived">Partially received</option>
          <option value="Received">Received</option>
          <option value="Cancelled">Cancelled</option>
        </select>
      </div>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading purchase orders…</EmptyState> : null}
      {!loading && !error && visible.length === 0 ? (
        <EmptyState>No purchase orders in this filter.</EmptyState>
      ) : null}
      {!loading && visible.length > 0 ? (
        <ul className="mt-4 divide-y divide-line border border-line">
          {visible.map((item) => (
            <li key={item.id}>
              <Link
                href={`/app/more/purchase-orders/${item.id}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <p className="font-medium">{item.number}</p>
                  <p className="text-xs text-muted">
                    {item.status} · {suppliers.get(item.supplierId)?.name ?? "Supplier"}
                    {item.expectedDate ? ` · due ${item.expectedDate}` : ""}
                  </p>
                </div>
                <span className="text-xs text-muted">{item.lineCount} lines</span>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </SectionCard>
  );
}
