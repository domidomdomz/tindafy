"use client";

import { useRouter } from "next/navigation";
import { useEffect, useMemo, useState } from "react";
import {
  EmptyState,
  NeedsBranchNotice,
  SectionCard,
  buttonClass,
  controlClass,
  formatQty,
  primaryButtonClass,
} from "@/components/inventory/ui";
import { useWorkspace } from "@/components/shell/workspace";
import { errorMessage } from "@/lib/api/problem";
import { getProduct, listProducts, type Product, type ProductSummary } from "@/lib/inventory/products";
import { formatMoney } from "@/lib/money";
import { loadOrgSettings } from "@/lib/org/client";
import { hasPosAccess } from "@/lib/pos/access";
import {
  addCartLine,
  calculateCartTotals,
  removeCartLine,
  setCartLineQuantity,
  type CartLine,
} from "@/lib/pos/cart";
import { getSnapshotCache } from "@/lib/pos/offline-runtime";
import {
  fetchPosSnapshot,
  productFromSnapshot,
  productSummariesFromSnapshot,
  type PosSnapshot,
} from "@/lib/pos/snapshot";
import { OfflineBanner } from "./OfflineBanner";
import { OfflineQueuePanel } from "./OfflineQueuePanel";
import { useOfflineQueue } from "./OfflineQueueProvider";
import { PaySheet } from "./PaySheet";

function filterCatalog(rows: ProductSummary[], query: string): ProductSummary[] {
  const trimmed = query.trim().toLowerCase();
  if (!trimmed) return rows;
  return rows.filter(
    (row) =>
      row.name.toLowerCase().includes(trimmed) ||
      row.sku.toLowerCase().includes(trimmed) ||
      (row.barcode?.toLowerCase().includes(trimmed) ?? false),
  );
}

export function PosCheckout() {
  const router = useRouter();
  const { session } = useWorkspace();
  const offline = useOfflineQueue();
  const canUsePos = hasPosAccess(session.role);
  const [query, setQuery] = useState("");
  const [catalog, setCatalog] = useState<ProductSummary[]>([]);
  const [snapshot, setSnapshot] = useState<PosSnapshot | null>(null);
  const [cart, setCart] = useState<CartLine[]>([]);
  const [taxPercent, setTaxPercent] = useState(0);
  const [taxLabel, setTaxLabel] = useState("VAT");
  const [currencyCode, setCurrencyCode] = useState("PHP");
  const [variantPicker, setVariantPicker] = useState<Product | null>(null);
  const [payOpen, setPayOpen] = useState(false);
  const [loadingCatalog, setLoadingCatalog] = useState(false);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [queuedNotice, setQueuedNotice] = useState<string | null>(null);

  useEffect(() => {
    if (!canUsePos) return;
    let cancelled = false;
    loadOrgSettings()
      .then((settings) => {
        if (cancelled) return;
        setTaxPercent(settings.taxPercent);
        setTaxLabel(settings.taxLabel);
        setCurrencyCode(settings.currencyCode);
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [canUsePos]);

  useEffect(() => {
    if (!canUsePos || !session.branchId) return;
    let cancelled = false;
    const branchId = session.branchId;
    const cache = getSnapshotCache();

    async function loadCatalog() {
      setLoadingCatalog(true);
      setLoadError(null);
      try {
        if (offline.online) {
          const nextSnapshot = await fetchPosSnapshot();
          if (cancelled) return;
          await cache.put(nextSnapshot);
          setSnapshot(nextSnapshot);
          const onlineRows = await listProducts(query);
          if (!cancelled) setCatalog(onlineRows.filter((row) => row.isActive));
        } else {
          const cached = await cache.get(branchId);
          if (cancelled) return;
          if (!cached) {
            setSnapshot(null);
            setCatalog([]);
            setLoadError("No cached catalog for this branch. Connect once to download a snapshot.");
            return;
          }
          setSnapshot(cached);
          setCatalog(filterCatalog(productSummariesFromSnapshot(cached), query));
        }
      } catch (caught) {
        if (cancelled) return;
        const cached = await cache.get(branchId);
        if (cached) {
          setSnapshot(cached);
          setCatalog(filterCatalog(productSummariesFromSnapshot(cached), query));
          setLoadError(null);
        } else {
          setLoadError(errorMessage(caught));
        }
      } finally {
        if (!cancelled) setLoadingCatalog(false);
      }
    }

    const handle = window.setTimeout(() => {
      void loadCatalog();
    }, 200);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [query, canUsePos, session.branchId, offline.online]);

  const totals = useMemo(() => calculateCartTotals(cart, taxPercent), [cart, taxPercent]);

  async function addProduct(productId: string) {
    setActionError(null);
    try {
      let product: Product | null = null;
      if (offline.online) {
        product = await getProduct(productId);
      } else if (snapshot) {
        product = productFromSnapshot(snapshot, productId);
      }
      if (!product) {
        setActionError("Product was not found in the cached catalog.");
        return;
      }
      if (!product.isActive) {
        setActionError("Cannot sell an inactive product.");
        return;
      }
      if (product.variants.length > 0) {
        const activeVariants = product.variants.filter((variant) => variant.isActive);
        if (activeVariants.length === 0) {
          setActionError("No active variants for this product.");
          return;
        }
        setVariantPicker(product);
        return;
      }
      setCart((lines) =>
        addCartLine(lines, {
          productId: product.id,
          productVariantId: null,
          lotId: null,
          name: product.name,
          sku: product.sku,
          unitPrice: product.price,
          isTaxable: product.isTaxable,
          quantity: 1,
        }),
      );
    } catch (caught) {
      setActionError(errorMessage(caught));
    }
  }

  function addVariant(product: Product, variantId: string) {
    const variant = product.variants.find((item) => item.id === variantId);
    if (!variant || !variant.isActive) {
      setActionError("Variant is not available.");
      return;
    }
    setCart((lines) =>
      addCartLine(lines, {
        productId: product.id,
        productVariantId: variant.id,
        lotId: null,
        name: `${product.name} — ${variant.name}`,
        sku: variant.sku,
        unitPrice: variant.price,
        isTaxable: product.isTaxable,
        quantity: 1,
      }),
    );
    setVariantPicker(null);
  }

  async function onSearchKeyDown(event: React.KeyboardEvent<HTMLInputElement>) {
    if (event.key !== "Enter") return;
    event.preventDefault();
    const trimmed = query.trim();
    if (!trimmed) return;
    const exact = catalog.find(
      (item) =>
        item.barcode?.toLowerCase() === trimmed.toLowerCase() ||
        item.sku.toLowerCase() === trimmed.toLowerCase(),
    );
    if (exact) {
      await addProduct(exact.id);
      setQuery("");
    }
  }

  if (!canUsePos) {
    return (
      <SectionCard
        title="POS"
        body="Checkout is for Owner, Manager, and Cashier. Inventory can manage stock from the Stock tab."
      />
    );
  }

  if (!session.branchId) {
    return (
      <SectionCard title="POS" body="Select an active branch before ringing up sales.">
        <NeedsBranchNotice />
      </SectionCard>
    );
  }

  return (
    <>
      <div className="space-y-3">
        <OfflineBanner online={offline.online} />
        <OfflineQueuePanel
          sales={offline.sales}
          currencyCode={currencyCode}
          busy={offline.busy}
          syncError={offline.syncError}
          onRetryAll={() => void offline.retryAll()}
          onRetryOne={(saleId) => void offline.retryOne(saleId)}
          onDiscard={(saleId) => void offline.discardSale(saleId)}
        />
      </div>

      <SectionCard title="POS" body="Search the catalog, build a cart, then take a manual payment.">
        {offline.pendingCount > 0 ? (
          <p className="mt-2 text-xs text-muted" data-testid="pending-sync-count">
            {offline.pendingCount} sale{offline.pendingCount === 1 ? "" : "s"} pending sync
          </p>
        ) : null}
        {queuedNotice ? <p className="mt-2 text-sm text-muted">{queuedNotice}</p> : null}

        <div className="mt-4">
          <label htmlFor="pos-search" className="sr-only">
            Search products
          </label>
          <input
            id="pos-search"
            type="search"
            value={query}
            onChange={(event) => {
              setLoadError(null);
              setQuery(event.target.value);
            }}
            onKeyDown={(event) => void onSearchKeyDown(event)}
            placeholder="Search name, SKU, or barcode"
            className={controlClass}
            autoComplete="off"
          />
          <p className="mt-1 text-xs text-muted">Press Enter to add an exact SKU or barcode match.</p>
        </div>

        {loadError ? <p className="mt-4 text-sm text-danger">{loadError}</p> : null}
        {actionError ? <p className="mt-4 text-sm text-danger">{actionError}</p> : null}

        {loadingCatalog ? <EmptyState>Loading catalog…</EmptyState> : null}
        {!loadingCatalog && catalog.length === 0 ? (
          <EmptyState>No products match.</EmptyState>
        ) : null}
        {!loadingCatalog && catalog.length > 0 ? (
          <ul className="mt-4 max-h-56 divide-y divide-line overflow-y-auto border border-line">
            {catalog.map((item) => (
              <li key={item.id}>
                <button
                  type="button"
                  className="flex w-full items-center justify-between gap-3 px-3 py-3 text-left text-sm"
                  onClick={() => void addProduct(item.id)}
                >
                  <div className="min-w-0">
                    <p className="truncate font-medium">{item.name}</p>
                    <p className="text-xs text-muted">
                      {item.sku}
                      {item.barcode ? ` · ${item.barcode}` : ""}
                    </p>
                  </div>
                  <p className="shrink-0 font-mono text-money">
                    {formatMoney(item.price, currencyCode)}
                  </p>
                </button>
              </li>
            ))}
          </ul>
        ) : null}

        {variantPicker ? (
          <div className="mt-4 border border-line bg-paper p-3">
            <div className="flex items-start justify-between gap-3">
              <div>
                <p className="font-medium">{variantPicker.name}</p>
                <p className="text-xs text-muted">Choose a variant</p>
              </div>
              <button type="button" className={buttonClass} onClick={() => setVariantPicker(null)}>
                Cancel
              </button>
            </div>
            <ul className="mt-3 divide-y divide-line border border-line bg-panel">
              {variantPicker.variants
                .filter((variant) => variant.isActive)
                .map((variant) => (
                  <li key={variant.id}>
                    <button
                      type="button"
                      className="flex w-full items-center justify-between gap-3 px-3 py-2.5 text-left text-sm"
                      onClick={() => addVariant(variantPicker, variant.id)}
                    >
                      <span>{variant.name}</span>
                      <span className="font-mono text-money">
                        {formatMoney(variant.price, currencyCode)}
                      </span>
                    </button>
                  </li>
                ))}
            </ul>
          </div>
        ) : null}

        <div className="mt-6">
          <h2 className="text-lg font-semibold tracking-tight">Cart</h2>
          {cart.length === 0 ? <EmptyState>Cart is empty.</EmptyState> : null}
          {cart.length > 0 ? (
            <ul className="mt-3 divide-y divide-line border border-line">
              {cart.map((line) => {
                const lineTotals = totals.lines.find((item) => item.key === line.key);
                return (
                  <li key={line.key} className="px-3 py-3">
                    <div className="flex items-start justify-between gap-3">
                      <div className="min-w-0">
                        <p className="truncate font-medium">{line.name}</p>
                        <p className="text-xs text-muted">
                          {line.sku} · {formatMoney(line.unitPrice, currencyCode)}
                          {line.isTaxable ? ` · ${taxLabel}` : ""}
                        </p>
                      </div>
                      <p className="shrink-0 font-mono text-money">
                        {formatMoney(lineTotals?.lineTotal ?? 0, currencyCode)}
                      </p>
                    </div>
                    <div className="mt-2 flex items-center gap-2">
                      <button
                        type="button"
                        className={buttonClass}
                        aria-label={`Decrease ${line.name}`}
                        onClick={() =>
                          setCart((lines) => setCartLineQuantity(lines, line.key, line.quantity - 1))
                        }
                      >
                        −
                      </button>
                      <span className="min-w-8 text-center font-mono text-sm">
                        {formatQty(line.quantity)}
                      </span>
                      <button
                        type="button"
                        className={buttonClass}
                        aria-label={`Increase ${line.name}`}
                        onClick={() =>
                          setCart((lines) => setCartLineQuantity(lines, line.key, line.quantity + 1))
                        }
                      >
                        +
                      </button>
                      <button
                        type="button"
                        className={`${buttonClass} ml-auto`}
                        onClick={() => setCart((lines) => removeCartLine(lines, line.key))}
                      >
                        Remove
                      </button>
                    </div>
                  </li>
                );
              })}
            </ul>
          ) : null}

          <dl className="mt-4 space-y-1 text-sm">
            <div className="flex justify-between gap-3">
              <dt className="text-muted">Subtotal</dt>
              <dd className="font-mono">{formatMoney(totals.subtotal, currencyCode)}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt className="text-muted">
                {taxLabel} ({taxPercent}%)
              </dt>
              <dd className="font-mono">{formatMoney(totals.taxTotal, currencyCode)}</dd>
            </div>
            <div className="flex justify-between gap-3 text-base font-semibold">
              <dt>Total</dt>
              <dd className="font-mono text-money">
                {formatMoney(totals.grandTotal, currencyCode)}
              </dd>
            </div>
          </dl>

          <button
            type="button"
            className={`${primaryButtonClass} mt-4 w-full`}
            disabled={cart.length === 0}
            onClick={() => setPayOpen(true)}
          >
            Pay {formatMoney(totals.grandTotal, currencyCode)}
          </button>
        </div>
      </SectionCard>

      <PaySheet
        open={payOpen}
        grandTotal={totals.grandTotal}
        currencyCode={currencyCode}
        taxLabel={taxLabel}
        taxTotal={totals.taxTotal}
        branchId={session.branchId}
        online={offline.online}
        lines={cart.map((line) => ({
          productId: line.productId,
          productVariantId: line.productVariantId,
          quantity: line.quantity,
          lotId: line.lotId,
        }))}
        onClose={() => setPayOpen(false)}
        onCompleted={(saleId) => {
          setCart([]);
          setPayOpen(false);
          setQueuedNotice(null);
          router.push(`/app/pos/receipt/${saleId}`);
        }}
        onQueued={async (input) => {
          await offline.enqueueSale(input);
          setCart([]);
          setPayOpen(false);
          setQueuedNotice("Sale queued offline — it will sync when you reconnect.");
        }}
      />
    </>
  );
}
