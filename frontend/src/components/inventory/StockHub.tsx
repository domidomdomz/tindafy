"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { filterLowStock } from "@/lib/inventory/alerts";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { listProducts } from "@/lib/inventory/products";
import {
  filterOpenPurchaseOrders,
  listPurchaseOrders,
  type PurchaseOrderSummary,
} from "@/lib/inventory/purchase-orders";
import { listNearExpiry, listStock, type NearExpiryLot, type StockItem } from "@/lib/inventory/stock";
import { loadOrgSettings } from "@/lib/org/client";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  NeedsBranchNotice,
  SectionCard,
  SubNav,
  buttonClass,
  formatQty,
  primaryButtonClass,
} from "./ui";

type Tab = "onHand" | "lowStock" | "nearExpiry" | "openPos";

export function StockHub() {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [tab, setTab] = useState<Tab>("onHand");
  const [stock, setStock] = useState<StockItem[]>([]);
  const [lowStock, setLowStock] = useState<
    ReturnType<typeof filterLowStock>
  >([]);
  const [nearExpiry, setNearExpiry] = useState<NearExpiryLot[]>([]);
  const [openPos, setOpenPos] = useState<PurchaseOrderSummary[]>([]);
  const [productNames, setProductNames] = useState<Map<string, string>>(new Map());
  const [threshold, setThreshold] = useState(5);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!session.branchId) return;

    let cancelled = false;

    Promise.all([
      listStock(),
      listProducts(),
      listNearExpiry(),
      listPurchaseOrders(),
      loadOrgSettings(),
    ])
      .then(([stockRows, products, nearExpiryRows, purchaseOrders, settings]) => {
        if (cancelled) return;
        setError(null);
        setStock(stockRows);
        setNearExpiry(nearExpiryRows);
        setOpenPos(filterOpenPurchaseOrders(purchaseOrders));
        setThreshold(settings.lowStockDefaultThreshold);
        setLowStock(
          filterLowStock(
            stockRows,
            products.map((product) => ({
              id: product.id,
              name: product.name,
              sku: product.sku,
              trackStock: product.trackStock,
              isActive: product.isActive,
            })),
            settings.lowStockDefaultThreshold,
          ),
        );
        setProductNames(new Map(products.map((product) => [product.id, product.name])));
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
  }, [session.branchId]);

  if (!session.branchId) {
    return (
      <SectionCard
        title="Stock"
        body="On-hand quantities, low stock, near-expiry lots, and open purchase orders for the active branch."
      >
        <NeedsBranchNotice />
        <SubNav
          items={[
            { href: "/app/stock/products", label: "Catalog" },
            { href: "/app/more/suppliers", label: "Suppliers" },
            { href: "/app/more/purchase-orders", label: "Purchase orders" },
          ]}
        />
      </SectionCard>
    );
  }

  const tabs: { id: Tab; label: string; count: number }[] = [
    { id: "onHand", label: "On hand", count: stock.length },
    { id: "lowStock", label: "Low stock", count: lowStock.length },
    { id: "nearExpiry", label: "Near expiry", count: nearExpiry.length },
    { id: "openPos", label: "Open POs", count: openPos.length },
  ];

  return (
    <SectionCard
      title="Stock"
      body={`Branch alerts use the org low-stock threshold (${threshold}) and near-expiry window.`}
    >
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/stock/products" className={buttonClass}>
          Catalog
        </Link>
        {canMutate ? (
          <>
            <Link href="/app/stock/adjust" className={buttonClass}>
              Adjust stock
            </Link>
            <Link href="/app/stock/products/new" className={primaryButtonClass}>
              New product
            </Link>
          </>
        ) : null}
        <Link href="/app/more/purchase-orders" className={buttonClass}>
          Purchase orders
        </Link>
      </div>

      <div className="mt-4 flex gap-1 overflow-x-auto border-b border-line">
        {tabs.map((item) => {
          const active = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              onClick={() => setTab(item.id)}
              className={`shrink-0 px-3 py-2 text-sm font-medium ${
                active ? "border-b-2 border-stall text-ink" : "text-muted"
              }`}
            >
              {item.label}
              <span className="ml-1 font-mono text-xs">{item.count}</span>
            </button>
          );
        })}
      </div>

      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading branch inventory…</EmptyState> : null}

      {!loading && !error && tab === "onHand" ? (
        stock.length === 0 ? (
          <EmptyState>No stock rows for this branch yet. Receive a PO or adjust stock.</EmptyState>
        ) : (
          <ul className="mt-4 divide-y divide-line border border-line">
            {stock.map((row) => (
              <li key={row.id} className="flex items-center justify-between gap-3 px-3 py-3 text-sm">
                <div className="min-w-0">
                  <p className="truncate font-medium">{productNames.get(row.productId) ?? row.productId}</p>
                  <p className="text-xs text-muted">
                    {row.productVariantId ? `Variant ${row.productVariantId.slice(0, 8)}` : "Base SKU"}
                  </p>
                </div>
                <p className="font-mono">{formatQty(row.quantityOnHand)}</p>
              </li>
            ))}
          </ul>
        )
      ) : null}

      {!loading && !error && tab === "lowStock" ? (
        lowStock.length === 0 ? (
          <EmptyState>No low-stock items at or below {threshold}.</EmptyState>
        ) : (
          <ul className="mt-4 divide-y divide-line border border-line">
            {lowStock.map((row) => (
              <li
                key={`${row.productId}:${row.productVariantId ?? "base"}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <Link
                    href={`/app/stock/products/${row.productId}`}
                    className="truncate font-medium underline-offset-2 hover:underline"
                  >
                    {row.productName}
                  </Link>
                  <p className="text-xs text-muted">{row.sku}</p>
                </div>
                <p className="font-mono text-danger">{formatQty(row.quantityOnHand)}</p>
              </li>
            ))}
          </ul>
        )
      ) : null}

      {!loading && !error && tab === "nearExpiry" ? (
        nearExpiry.length === 0 ? (
          <EmptyState>No lots within the near-expiry window.</EmptyState>
        ) : (
          <ul className="mt-4 divide-y divide-line border border-line">
            {nearExpiry.map((row) => (
              <li key={row.id} className="flex items-center justify-between gap-3 px-3 py-3 text-sm">
                <div className="min-w-0">
                  <p className="truncate font-medium">{row.productName}</p>
                  <p className="text-xs text-muted">
                    {row.lotCode} · exp {row.expiryDate}
                  </p>
                </div>
                <p className="font-mono">{formatQty(row.quantity)}</p>
              </li>
            ))}
          </ul>
        )
      ) : null}

      {!loading && !error && tab === "openPos" ? (
        openPos.length === 0 ? (
          <EmptyState>No ordered or partially received purchase orders.</EmptyState>
        ) : (
          <ul className="mt-4 divide-y divide-line border border-line">
            {openPos.map((row) => (
              <li key={row.id}>
                <Link
                  href={`/app/more/purchase-orders/${row.id}`}
                  className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
                >
                  <div className="min-w-0">
                    <p className="font-medium">{row.number}</p>
                    <p className="text-xs text-muted">{row.status}</p>
                  </div>
                  <span className="text-xs text-muted">{row.lineCount} lines</span>
                </Link>
              </li>
            ))}
          </ul>
        )
      ) : null}
    </SectionCard>
  );
}
