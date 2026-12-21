"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { listProducts, type ProductSummary } from "@/lib/inventory/products";
import { formatMoney } from "@/lib/money";
import { useWorkspace } from "@/components/shell/workspace";
import { EmptyState, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

export function ProductList() {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [query, setQuery] = useState("");
  const [items, setItems] = useState<ProductSummary[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      listProducts(query)
        .then((rows) => {
          if (!cancelled) setItems(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) setError(errorMessage(caught));
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 200);

    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [query]);

  return (
    <SectionCard title="Catalog" body="Search by name, SKU, or barcode.">
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/stock" className={buttonClass}>
          Back to stock
        </Link>
        {canMutate ? (
          <Link href="/app/stock/products/new" className={primaryButtonClass}>
            New product
          </Link>
        ) : null}
      </div>
      <div className="mt-4">
        <input
          type="search"
          value={query}
          onChange={(event) => {
            setError(null);
            setQuery(event.target.value);
          }}
          placeholder="Search products"
          className={controlClass}
          aria-label="Search products"
        />
      </div>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading catalog…</EmptyState> : null}
      {!loading && !error && items.length === 0 ? <EmptyState>No products match.</EmptyState> : null}
      {!loading && items.length > 0 ? (
        <ul className="mt-4 divide-y divide-line border border-line">
          {items.map((item) => (
            <li key={item.id}>
              <Link
                href={`/app/stock/products/${item.id}`}
                className="flex items-center justify-between gap-3 px-3 py-3 text-sm"
              >
                <div className="min-w-0">
                  <p className="truncate font-medium">{item.name}</p>
                  <p className="text-xs text-muted">
                    {item.sku}
                    {item.isActive ? "" : " · inactive"}
                    {item.trackExpiry ? " · expiry" : ""}
                  </p>
                </div>
                <p className="font-mono text-money">{formatMoney(item.price)}</p>
              </Link>
            </li>
          ))}
        </ul>
      ) : null}
    </SectionCard>
  );
}
