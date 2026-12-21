"use client";

import Link from "next/link";
import { useEffect, useMemo, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { hasInventoryAccess, hasManagerAccess } from "@/lib/inventory/access";
import { getProduct, type Product } from "@/lib/inventory/products";
import {
  cancelPurchaseOrder,
  closeShortPurchaseOrder,
  getPurchaseOrder,
  orderPurchaseOrder,
  receivePurchaseOrder,
  remainingQty,
  type PurchaseOrder,
  type PurchaseOrderLine,
  type ReceiveGoodsLine,
} from "@/lib/inventory/purchase-orders";
import { getSupplier, type Supplier } from "@/lib/inventory/suppliers";
import { formatMoney } from "@/lib/money";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  Field,
  SectionCard,
  buttonClass,
  controlClass,
  formatQty,
  primaryButtonClass,
} from "./ui";

type ReceiveLineState = {
  purchaseOrderLineId: string;
  quantity: string;
  lotCode: string;
  expiryDate: string;
};

function buildReceiveState(lines: PurchaseOrderLine[]): ReceiveLineState[] {
  return lines
    .filter((line) => remainingQty(line) > 0)
    .map((line) => ({
      purchaseOrderLineId: line.id,
      quantity: "",
      lotCode: "",
      expiryDate: "",
    }));
}

export function PurchaseOrderDetail({ purchaseOrderId }: { purchaseOrderId: string }) {
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const canCloseShort = hasManagerAccess(session.role);
  const [po, setPo] = useState<PurchaseOrder | null>(null);
  const [supplier, setSupplier] = useState<Supplier | null>(null);
  const [products, setProducts] = useState<Map<string, Product>>(new Map());
  const [receiveLines, setReceiveLines] = useState<ReceiveLineState[]>([]);
  const [invoiceRef, setInvoiceRef] = useState("");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      try {
        const loaded = await getPurchaseOrder(purchaseOrderId);
        if (cancelled) return;
        setLoadError(null);
        setPo(loaded);
        setReceiveLines(buildReceiveState(loaded.lines));

        const productIds = [...new Set(loaded.lines.map((line) => line.productId))];
        const [supplierRow, productRows] = await Promise.all([
          getSupplier(loaded.supplierId),
          Promise.all(productIds.map((id) => getProduct(id))),
        ]);
        if (cancelled) return;
        setSupplier(supplierRow);
        setProducts(new Map(productRows.map((product) => [product.id, product])));
      } catch (caught: unknown) {
        if (!cancelled) setLoadError(errorMessage(caught));
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    void load();
    return () => {
      cancelled = true;
    };
  }, [purchaseOrderId]);

  const canReceive =
    canMutate &&
    session.branchId != null &&
    po != null &&
    session.branchId === po.branchId &&
    (po.status === "Ordered" || po.status === "PartiallyReceived");

  const lineById = useMemo(() => {
    const map = new Map<string, PurchaseOrderLine>();
    for (const line of po?.lines ?? []) map.set(line.id, line);
    return map;
  }, [po]);

  async function refreshOrder() {
    const loaded = await getPurchaseOrder(purchaseOrderId);
    setPo(loaded);
    setReceiveLines(buildReceiveState(loaded.lines));
    const productIds = [...new Set(loaded.lines.map((line) => line.productId))];
    const productRows = await Promise.all(productIds.map((id) => getProduct(id)));
    setProducts(new Map(productRows.map((product) => [product.id, product])));
  }

  async function runAction(action: () => Promise<unknown>) {
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      await action();
      await refreshOrder();
      setPending(false);
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  async function onReceive(event: React.FormEvent) {
    event.preventDefault();
    if (!po || !canReceive) return;
    const lines: ReceiveGoodsLine[] = [];
    for (const row of receiveLines) {
      const qty = Number(row.quantity);
      if (!row.quantity.trim() || !Number.isFinite(qty) || qty <= 0) continue;
      const poLine = lineById.get(row.purchaseOrderLineId);
      if (!poLine) continue;
      const product = products.get(poLine.productId);
      if (product?.trackExpiry) {
        if (!row.lotCode.trim() || !row.expiryDate) {
          setLocalError(`Lot code and expiry are required for ${product.name}.`);
          return;
        }
      }
      if (qty > remainingQty(poLine)) {
        setLocalError(`Cannot over-receive line ${poLine.lineNumber}.`);
        return;
      }
      lines.push({
        purchaseOrderLineId: row.purchaseOrderLineId,
        quantity: qty,
        lotCode: row.lotCode.trim() || null,
        expiryDate: row.expiryDate || null,
      });
    }
    if (lines.length === 0) {
      setLocalError("Enter at least one received quantity.");
      return;
    }
    await runAction(() =>
      receivePurchaseOrder(po.id, {
        supplierInvoiceRef: invoiceRef.trim() || null,
        lines,
      }),
    );
    setInvoiceRef("");
  }

  if (loading) {
    return (
      <SectionCard title="Purchase order">
        <EmptyState>Loading purchase order…</EmptyState>
      </SectionCard>
    );
  }

  if (loadError || !po) {
    return (
      <SectionCard title="Purchase order">
        <p className="mt-4 text-sm text-danger">{loadError ?? "Purchase order was not found."}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard title={po.number} body={`${po.status} · ${supplier?.name ?? "Supplier"}`}>
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/more/purchase-orders" className={buttonClass}>
          All POs
        </Link>
        {canMutate && po.status === "Draft" ? (
          <>
            <Link href={`/app/more/purchase-orders/${po.id}/edit`} className={buttonClass}>
              Edit draft
            </Link>
            <button
              type="button"
              className={primaryButtonClass}
              disabled={pending}
              onClick={() => void runAction(() => orderPurchaseOrder(po.id))}
            >
              Mark ordered
            </button>
            <button
              type="button"
              className={buttonClass}
              disabled={pending}
              onClick={() => void runAction(() => cancelPurchaseOrder(po.id))}
            >
              Cancel
            </button>
          </>
        ) : null}
        {canMutate && po.status === "Ordered" ? (
          <button
            type="button"
            className={buttonClass}
            disabled={pending}
            onClick={() => void runAction(() => cancelPurchaseOrder(po.id))}
          >
            Cancel
          </button>
        ) : null}
        {canCloseShort && po.status === "PartiallyReceived" ? (
          <button
            type="button"
            className={buttonClass}
            disabled={pending}
            onClick={() => void runAction(() => closeShortPurchaseOrder(po.id))}
          >
            Close short
          </button>
        ) : null}
      </div>

      <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-2">
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Expected</dt>
          <dd className="mt-1">{po.expectedDate ?? "—"}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Notes</dt>
          <dd className="mt-1">{po.notes ?? "—"}</dd>
        </div>
      </dl>

      <div className="mt-4">
        <h2 className="text-sm font-semibold">Lines</h2>
        <ul className="mt-2 divide-y divide-line border border-line">
          {po.lines.map((line) => {
            const product = products.get(line.productId);
            return (
              <li key={line.id} className="px-3 py-3 text-sm">
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="font-medium">
                      {product?.name ?? line.productId}
                      {product?.trackExpiry ? " · expiry" : ""}
                    </p>
                    <p className="text-xs text-muted">
                      Ordered {formatQty(line.orderedQty)} · received {formatQty(line.receivedQty)} ·
                      remaining {formatQty(remainingQty(line))}
                    </p>
                  </div>
                  <p className="font-mono text-money">{formatMoney(line.unitCost)}</p>
                </div>
              </li>
            );
          })}
        </ul>
      </div>

      {canReceive ? (
        <form className="mt-6 grid gap-3 border border-line p-4" onSubmit={(event) => void onReceive(event)}>
          <h2 className="text-sm font-semibold">Receive goods</h2>
          <p className="text-xs text-muted">
            Active branch must match the PO destination. Over-receive is blocked.
          </p>
          <Field id="invoiceRef" label="Supplier invoice / DR ref">
            <input
              id="invoiceRef"
              className={controlClass}
              value={invoiceRef}
              disabled={pending}
              onChange={(event) => setInvoiceRef(event.target.value)}
            />
          </Field>
          {receiveLines.map((row) => {
            const line = lineById.get(row.purchaseOrderLineId);
            if (!line) return null;
            const product = products.get(line.productId);
            return (
              <div key={row.purchaseOrderLineId} className="grid gap-2 border border-line p-3">
                <p className="text-sm font-medium">
                  {product?.name ?? line.productId} · remaining {formatQty(remainingQty(line))}
                </p>
                <Field id={`recv-qty-${row.purchaseOrderLineId}`} label="Qty this receipt">
                  <input
                    id={`recv-qty-${row.purchaseOrderLineId}`}
                    inputMode="decimal"
                    className={controlClass}
                    value={row.quantity}
                    disabled={pending}
                    onChange={(event) =>
                      setReceiveLines((current) =>
                        current.map((item) =>
                          item.purchaseOrderLineId === row.purchaseOrderLineId
                            ? { ...item, quantity: event.target.value }
                            : item,
                        ),
                      )
                    }
                  />
                </Field>
                {product?.trackExpiry ? (
                  <div className="grid gap-2 sm:grid-cols-2">
                    <Field id={`lot-${row.purchaseOrderLineId}`} label="Lot code">
                      <input
                        id={`lot-${row.purchaseOrderLineId}`}
                        className={controlClass}
                        value={row.lotCode}
                        disabled={pending}
                        onChange={(event) =>
                          setReceiveLines((current) =>
                            current.map((item) =>
                              item.purchaseOrderLineId === row.purchaseOrderLineId
                                ? { ...item, lotCode: event.target.value }
                                : item,
                            ),
                          )
                        }
                      />
                    </Field>
                    <Field id={`exp-${row.purchaseOrderLineId}`} label="Expiry">
                      <input
                        id={`exp-${row.purchaseOrderLineId}`}
                        type="date"
                        className={controlClass}
                        value={row.expiryDate}
                        disabled={pending}
                        onChange={(event) =>
                          setReceiveLines((current) =>
                            current.map((item) =>
                              item.purchaseOrderLineId === row.purchaseOrderLineId
                                ? { ...item, expiryDate: event.target.value }
                                : item,
                            ),
                          )
                        }
                      />
                    </Field>
                  </div>
                ) : null}
              </div>
            );
          })}
          {receiveLines.length === 0 ? (
            <p className="text-sm text-muted">Nothing left to receive on this PO.</p>
          ) : (
            <button type="submit" disabled={pending} className={primaryButtonClass}>
              {pending ? "Receiving…" : "Post goods receipt"}
            </button>
          )}
        </form>
      ) : null}

      {po.status === "Ordered" || po.status === "PartiallyReceived" ? (
        session.branchId !== po.branchId ? (
          <p className="mt-4 text-sm text-muted">
            Switch to the PO destination branch before receiving goods.
          </p>
        ) : null
      ) : null}

      <ProblemAlert problem={problem} />
      {localError ? <p className="mt-3 text-sm text-danger">{localError}</p> : null}
    </SectionCard>
  );
}
