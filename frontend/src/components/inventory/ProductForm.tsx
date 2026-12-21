"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { hasInventoryAccess } from "@/lib/inventory/access";
import {
  createProduct,
  getProduct,
  updateProduct,
  type Product,
  type ProductWrite,
} from "@/lib/inventory/products";
import { useWorkspace } from "@/components/shell/workspace";
import { Field, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

type FormState = {
  name: string;
  sku: string;
  barcode: string;
  price: string;
  cost: string;
  trackStock: boolean;
  trackExpiry: boolean;
  isTaxable: boolean;
  isActive: boolean;
};

function emptyForm(): FormState {
  return {
    name: "",
    sku: "",
    barcode: "",
    price: "",
    cost: "",
    trackStock: true,
    trackExpiry: false,
    isTaxable: true,
    isActive: true,
  };
}

function fromProduct(product: Product): FormState {
  return {
    name: product.name,
    sku: product.sku,
    barcode: product.barcode ?? "",
    price: String(product.price),
    cost: String(product.cost),
    trackStock: product.trackStock,
    trackExpiry: product.trackExpiry,
    isTaxable: product.isTaxable,
    isActive: product.isActive,
  };
}

function toWrite(form: FormState): ProductWrite | string {
  const price = Number(form.price);
  const cost = Number(form.cost);
  if (!form.name.trim()) return "Name is required.";
  if (!form.sku.trim()) return "SKU is required.";
  if (!Number.isFinite(price) || price < 0) return "Price must be a non-negative number.";
  if (!Number.isFinite(cost) || cost < 0) return "Cost must be a non-negative number.";
  return {
    name: form.name.trim(),
    sku: form.sku.trim(),
    barcode: form.barcode.trim() || null,
    price,
    cost,
    trackStock: form.trackStock,
    trackExpiry: form.trackExpiry,
    isTaxable: form.isTaxable,
    isActive: form.isActive,
  };
}

export function ProductForm({ productId }: { productId?: string }) {
  const router = useRouter();
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    if (!productId) return;
    let cancelled = false;
    getProduct(productId)
      .then((product) => {
        if (!cancelled) setForm(fromProduct(product));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [productId]);

  async function onSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!canMutate) return;
    const write = toWrite(form);
    if (typeof write === "string") {
      setLocalError(write);
      return;
    }
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      const saved = productId
        ? await updateProduct(productId, write)
        : await createProduct(write);
      router.replace(`/app/stock/products/${saved.id}`);
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  if (loadError) {
    return (
      <SectionCard title={productId ? "Edit product" : "New product"}>
        <p className="mt-4 text-sm text-danger">{loadError}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard
      title={productId ? "Edit product" : "New product"}
      body="Prices and costs are stored in PHP. Track expiry for FEFO lots on receive."
    >
      <div className="mt-4">
        <Link href={productId ? `/app/stock/products/${productId}` : "/app/stock/products"} className={buttonClass}>
          Cancel
        </Link>
      </div>
      <form className="mt-4 grid gap-3" onSubmit={(event) => void onSubmit(event)}>
        <Field id="name" label="Name" error={fieldError(problem, "name")}>
          <input
            id="name"
            className={controlClass}
            value={form.name}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))}
          />
        </Field>
        <Field id="sku" label="SKU" error={fieldError(problem, "sku")}>
          <input
            id="sku"
            className={controlClass}
            value={form.sku}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, sku: event.target.value }))}
          />
        </Field>
        <Field id="barcode" label="Barcode" error={fieldError(problem, "barcode")}>
          <input
            id="barcode"
            className={controlClass}
            value={form.barcode}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, barcode: event.target.value }))}
          />
        </Field>
        <div className="grid gap-3 sm:grid-cols-2">
          <Field id="price" label="Price (PHP)" error={fieldError(problem, "price")}>
            <input
              id="price"
              inputMode="decimal"
              className={controlClass}
              value={form.price}
              disabled={!canMutate || pending}
              onChange={(event) => setForm((current) => ({ ...current, price: event.target.value }))}
            />
          </Field>
          <Field id="cost" label="Cost (PHP)" error={fieldError(problem, "cost")}>
            <input
              id="cost"
              inputMode="decimal"
              className={controlClass}
              value={form.cost}
              disabled={!canMutate || pending}
              onChange={(event) => setForm((current) => ({ ...current, cost: event.target.value }))}
            />
          </Field>
        </div>
        <label className="flex items-center gap-2 text-sm">
          <input
            type="checkbox"
            checked={form.trackStock}
            disabled={!canMutate || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, trackStock: event.target.checked }))
            }
          />
          Track stock
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input
            type="checkbox"
            checked={form.trackExpiry}
            disabled={!canMutate || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, trackExpiry: event.target.checked }))
            }
          />
          Track expiry (lots / FEFO)
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input
            type="checkbox"
            checked={form.isTaxable}
            disabled={!canMutate || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, isTaxable: event.target.checked }))
            }
          />
          Taxable
        </label>
        <label className="flex items-center gap-2 text-sm">
          <input
            type="checkbox"
            checked={form.isActive}
            disabled={!canMutate || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, isActive: event.target.checked }))
            }
          />
          Active
        </label>
        <ProblemAlert problem={problem} />
        {localError ? <p className="text-sm text-danger">{localError}</p> : null}
        {canMutate ? (
          <button type="submit" disabled={pending} className={primaryButtonClass}>
            {pending ? "Saving…" : productId ? "Save product" : "Create product"}
          </button>
        ) : (
          <p className="text-sm text-muted">Your role can view catalog items but not edit them.</p>
        )}
      </form>
    </SectionCard>
  );
}
