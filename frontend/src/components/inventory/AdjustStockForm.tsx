"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { listProducts, type ProductSummary } from "@/lib/inventory/products";
import { adjustStock } from "@/lib/inventory/stock";
import { useWorkspace } from "@/components/shell/workspace";
import {
  Field,
  NeedsBranchNotice,
  SectionCard,
  buttonClass,
  controlClass,
  primaryButtonClass,
} from "./ui";

export function AdjustStockForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [products, setProducts] = useState<ProductSummary[]>([]);
  const [productId, setProductId] = useState(searchParams.get("productId") ?? "");
  const [quantityDelta, setQuantityDelta] = useState("");
  const [reason, setReason] = useState("");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    listProducts()
      .then((rows) => {
        if (cancelled) return;
        setProducts(rows.filter((row) => row.trackStock && row.isActive));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, []);

  async function onSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!canMutate || !session.branchId) return;
    const delta = Number(quantityDelta);
    if (!productId) {
      setLocalError("Choose a product.");
      return;
    }
    if (!Number.isFinite(delta) || delta === 0) {
      setLocalError("Enter a non-zero quantity delta.");
      return;
    }
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      await adjustStock({
        productId,
        quantityDelta: delta,
        reason: reason.trim() || null,
      });
      router.replace("/app/stock");
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  return (
    <SectionCard
      title="Adjust stock"
      body="Use adjustments for count corrections only. Normal inbound stock should come from purchase order goods receipt."
    >
      <div className="mt-4">
        <Link href="/app/stock" className={buttonClass}>
          Back to stock
        </Link>
      </div>
      {!session.branchId ? <NeedsBranchNotice /> : null}
      {loadError ? <p className="mt-4 text-sm text-danger">{loadError}</p> : null}
      <form className="mt-4 grid gap-3" onSubmit={(event) => void onSubmit(event)}>
        <Field id="productId" label="Product" error={fieldError(problem, "productId")}>
          <select
            id="productId"
            className={controlClass}
            value={productId}
            disabled={!canMutate || pending || !session.branchId}
            onChange={(event) => setProductId(event.target.value)}
          >
            <option value="">Select product</option>
            {products.map((product) => (
              <option key={product.id} value={product.id}>
                {product.name} ({product.sku})
              </option>
            ))}
          </select>
        </Field>
        <Field id="quantityDelta" label="Quantity delta" error={fieldError(problem, "quantityDelta")}>
          <input
            id="quantityDelta"
            inputMode="decimal"
            className={controlClass}
            value={quantityDelta}
            disabled={!canMutate || pending || !session.branchId}
            onChange={(event) => setQuantityDelta(event.target.value)}
            placeholder="e.g. -2 or 3"
          />
        </Field>
        <Field id="reason" label="Reason" error={fieldError(problem, "reason")}>
          <input
            id="reason"
            className={controlClass}
            value={reason}
            disabled={!canMutate || pending || !session.branchId}
            onChange={(event) => setReason(event.target.value)}
            placeholder="Cycle count"
          />
        </Field>
        <ProblemAlert problem={problem} />
        {localError ? <p className="text-sm text-danger">{localError}</p> : null}
        {canMutate && session.branchId ? (
          <button type="submit" disabled={pending} className={primaryButtonClass}>
            {pending ? "Saving…" : "Post adjustment"}
          </button>
        ) : null}
      </form>
    </SectionCard>
  );
}
