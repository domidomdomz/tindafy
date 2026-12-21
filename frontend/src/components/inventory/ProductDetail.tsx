"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { getProduct, type Product } from "@/lib/inventory/products";
import { listLots, listStock, type Lot, type StockItem } from "@/lib/inventory/stock";
import { formatMoney } from "@/lib/money";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  SectionCard,
  buttonClass,
  formatQty,
  primaryButtonClass,
} from "./ui";

export function ProductDetail({ productId }: { productId: string }) {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [product, setProduct] = useState<Product | null>(null);
  const [stock, setStock] = useState<StockItem[]>([]);
  const [lots, setLots] = useState<Lot[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    const stockPromise = session.branchId
      ? Promise.all([listStock(), listLots({ productId })])
      : Promise.resolve([[], []] as [StockItem[], Lot[]]);

    Promise.all([getProduct(productId), stockPromise])
      .then(([loaded, [stockRows, lotRows]]) => {
        if (cancelled) return;
        setError(null);
        setProduct(loaded);
        setStock(stockRows.filter((row) => row.productId === productId));
        setLots(lotRows);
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
  }, [productId, session.branchId]);

  if (loading) {
    return (
      <SectionCard title="Product">
        <EmptyState>Loading product…</EmptyState>
      </SectionCard>
    );
  }

  if (error || !product) {
    return (
      <SectionCard title="Product">
        <p className="mt-4 text-sm text-danger">{error ?? "Product was not found."}</p>
        <div className="mt-4">
          <Link href="/app/stock/products" className={buttonClass}>
            Back to catalog
          </Link>
        </div>
      </SectionCard>
    );
  }

  const onHand = stock.reduce((sum, row) => sum + row.quantityOnHand, 0);

  return (
    <SectionCard title={product.name} body={`${product.sku}${product.barcode ? ` · ${product.barcode}` : ""}`}>
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/stock/products" className={buttonClass}>
          Catalog
        </Link>
        {canMutate ? (
          <>
            <Link href={`/app/stock/products/${product.id}/edit`} className={buttonClass}>
              Edit
            </Link>
            <Link
              href={`/app/stock/adjust?productId=${product.id}`}
              className={primaryButtonClass}
            >
              Adjust stock
            </Link>
          </>
        ) : null}
      </div>

      <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Price</dt>
          <dd className="mt-1 font-mono text-money">{formatMoney(product.price)}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Cost</dt>
          <dd className="mt-1 font-mono text-money">{formatMoney(product.cost)}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Flags</dt>
          <dd className="mt-1">
            {[
              product.isActive ? "Active" : "Inactive",
              product.trackStock ? "Track stock" : null,
              product.trackExpiry ? "Track expiry" : null,
              product.isTaxable ? "Taxable" : null,
            ]
              .filter(Boolean)
              .join(" · ")}
          </dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">On hand (branch)</dt>
          <dd className="mt-1 font-mono">
            {session.branchId ? formatQty(onHand) : "Select a branch"}
          </dd>
        </div>
      </dl>

      {product.variants.length > 0 ? (
        <div className="mt-4">
          <h2 className="text-sm font-semibold">Variants</h2>
          <ul className="mt-2 divide-y divide-line border border-line">
            {product.variants.map((variant) => (
              <li key={variant.id} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                <div>
                  <p className="font-medium">{variant.name}</p>
                  <p className="text-xs text-muted">{variant.sku}</p>
                </div>
                <p className="font-mono text-money">{formatMoney(variant.price)}</p>
              </li>
            ))}
          </ul>
        </div>
      ) : null}

      {session.branchId && lots.length > 0 ? (
        <div className="mt-4">
          <h2 className="text-sm font-semibold">Lots (FEFO)</h2>
          <ul className="mt-2 divide-y divide-line border border-line">
            {lots.map((lot) => (
              <li key={lot.id} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                <div>
                  <p className="font-medium">{lot.lotCode}</p>
                  <p className="text-xs text-muted">Exp {lot.expiryDate}</p>
                </div>
                <p className="font-mono">{formatQty(lot.quantity)}</p>
              </li>
            ))}
          </ul>
        </div>
      ) : null}
    </SectionCard>
  );
}
