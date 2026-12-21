"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { hasInventoryAccess } from "@/lib/inventory/access";
import { listProducts, type ProductSummary } from "@/lib/inventory/products";
import {
  createPurchaseOrder,
  getPurchaseOrder,
  updatePurchaseOrder,
  type PurchaseOrder,
  type PurchaseOrderWrite,
} from "@/lib/inventory/purchase-orders";
import { listSuppliers, type Supplier } from "@/lib/inventory/suppliers";
import { loadBranches, type Branch } from "@/lib/org/client";
import { useWorkspace } from "@/components/shell/workspace";
import { Field, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

type LineForm = {
  productId: string;
  orderedQty: string;
  unitCost: string;
};

type FormState = {
  supplierId: string;
  branchId: string;
  expectedDate: string;
  notes: string;
  lines: LineForm[];
};

function emptyLine(): LineForm {
  return { productId: "", orderedQty: "1", unitCost: "0" };
}

function emptyForm(branchId: string | null): FormState {
  return {
    supplierId: "",
    branchId: branchId ?? "",
    expectedDate: "",
    notes: "",
    lines: [emptyLine()],
  };
}

function fromPurchaseOrder(po: PurchaseOrder): FormState {
  return {
    supplierId: po.supplierId,
    branchId: po.branchId,
    expectedDate: po.expectedDate ?? "",
    notes: po.notes ?? "",
    lines:
      po.lines.length > 0
        ? po.lines.map((line) => ({
            productId: line.productId,
            orderedQty: String(line.orderedQty),
            unitCost: String(line.unitCost),
          }))
        : [emptyLine()],
  };
}

function toWrite(form: FormState): PurchaseOrderWrite | string {
  if (!form.supplierId) return "Choose a supplier.";
  if (!form.branchId) return "Choose a destination branch.";
  const lines = [];
  for (const [index, line] of form.lines.entries()) {
    const orderedQty = Number(line.orderedQty);
    const unitCost = Number(line.unitCost);
    if (!line.productId) return `Line ${index + 1}: choose a product.`;
    if (!Number.isFinite(orderedQty) || orderedQty <= 0) {
      return `Line ${index + 1}: ordered qty must be greater than zero.`;
    }
    if (!Number.isFinite(unitCost) || unitCost < 0) {
      return `Line ${index + 1}: unit cost must be a non-negative number.`;
    }
    lines.push({ productId: line.productId, orderedQty, unitCost });
  }
  if (lines.length === 0) return "Add at least one line.";
  return {
    supplierId: form.supplierId,
    branchId: form.branchId,
    expectedDate: form.expectedDate.trim() || null,
    notes: form.notes.trim() || null,
    lines,
  };
}

export function PurchaseOrderForm({ purchaseOrderId }: { purchaseOrderId?: string }) {
  const router = useRouter();
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [form, setForm] = useState<FormState>(() => emptyForm(session.branchId));
  const [suppliers, setSuppliers] = useState<Supplier[]>([]);
  const [branches, setBranches] = useState<Branch[]>([]);
  const [products, setProducts] = useState<ProductSummary[]>([]);
  const [status, setStatus] = useState<string | null>(null);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    Promise.all([listSuppliers(), loadBranches(), listProducts()])
      .then(([supplierRows, branchRows, productRows]) => {
        if (cancelled) return;
        setSuppliers(supplierRows.filter((row) => row.isActive));
        setBranches(branchRows.filter((row) => row.isActive));
        setProducts(productRows.filter((row) => row.isActive));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (!purchaseOrderId) return;
    let cancelled = false;
    getPurchaseOrder(purchaseOrderId)
      .then((po) => {
        if (cancelled) return;
        setForm(fromPurchaseOrder(po));
        setStatus(po.status);
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [purchaseOrderId]);

  const editable = canMutate && (!purchaseOrderId || status === "Draft");

  async function onSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!editable) return;
    const write = toWrite(form);
    if (typeof write === "string") {
      setLocalError(write);
      return;
    }
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      const saved = purchaseOrderId
        ? await updatePurchaseOrder(purchaseOrderId, write)
        : await createPurchaseOrder(write);
      router.replace(`/app/more/purchase-orders/${saved.id}`);
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  if (loadError) {
    return (
      <SectionCard title={purchaseOrderId ? "Edit purchase order" : "New purchase order"}>
        <p className="mt-4 text-sm text-danger">{loadError}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard
      title={purchaseOrderId ? "Edit purchase order" : "New purchase order"}
      body="Lines lock when the PO is ordered. Assign a destination branch before receiving."
    >
      <div className="mt-4">
        <Link
          href={
            purchaseOrderId
              ? `/app/more/purchase-orders/${purchaseOrderId}`
              : "/app/more/purchase-orders"
          }
          className={buttonClass}
        >
          Cancel
        </Link>
      </div>
      <form className="mt-4 grid gap-3" onSubmit={(event) => void onSubmit(event)}>
        <Field id="supplierId" label="Supplier" error={fieldError(problem, "supplierId")}>
          <select
            id="supplierId"
            className={controlClass}
            value={form.supplierId}
            disabled={!editable || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, supplierId: event.target.value }))
            }
          >
            <option value="">Select supplier</option>
            {suppliers.map((supplier) => (
              <option key={supplier.id} value={supplier.id}>
                {supplier.name}
              </option>
            ))}
          </select>
        </Field>
        <Field id="branchId" label="Destination branch" error={fieldError(problem, "branchId")}>
          <select
            id="branchId"
            className={controlClass}
            value={form.branchId}
            disabled={!editable || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, branchId: event.target.value }))
            }
          >
            <option value="">Select branch</option>
            {branches.map((branch) => (
              <option key={branch.id} value={branch.id}>
                {branch.name}
              </option>
            ))}
          </select>
        </Field>
        <Field id="expectedDate" label="Expected date" error={fieldError(problem, "expectedDate")}>
          <input
            id="expectedDate"
            type="date"
            className={controlClass}
            value={form.expectedDate}
            disabled={!editable || pending}
            onChange={(event) =>
              setForm((current) => ({ ...current, expectedDate: event.target.value }))
            }
          />
        </Field>
        <Field id="notes" label="Notes" error={fieldError(problem, "notes")}>
          <textarea
            id="notes"
            className="min-h-20 w-full border border-line bg-panel px-3 py-2 text-base text-ink outline-none"
            value={form.notes}
            disabled={!editable || pending}
            onChange={(event) => setForm((current) => ({ ...current, notes: event.target.value }))}
          />
        </Field>

        <div className="grid gap-3">
          <div className="flex items-center justify-between gap-2">
            <h2 className="text-sm font-semibold">Lines</h2>
            {editable ? (
              <button
                type="button"
                className={buttonClass}
                onClick={() =>
                  setForm((current) => ({ ...current, lines: [...current.lines, emptyLine()] }))
                }
              >
                Add line
              </button>
            ) : null}
          </div>
          {form.lines.map((line, index) => (
            <div key={index} className="grid gap-2 border border-line p-3">
              <Field id={`product-${index}`} label={`Product ${index + 1}`}>
                <select
                  id={`product-${index}`}
                  className={controlClass}
                  value={line.productId}
                  disabled={!editable || pending}
                  onChange={(event) =>
                    setForm((current) => ({
                      ...current,
                      lines: current.lines.map((row, rowIndex) =>
                        rowIndex === index ? { ...row, productId: event.target.value } : row,
                      ),
                    }))
                  }
                >
                  <option value="">Select product</option>
                  {products.map((product) => (
                    <option key={product.id} value={product.id}>
                      {product.name} ({product.sku})
                    </option>
                  ))}
                </select>
              </Field>
              <div className="grid gap-2 sm:grid-cols-2">
                <Field id={`qty-${index}`} label="Ordered qty">
                  <input
                    id={`qty-${index}`}
                    inputMode="decimal"
                    className={controlClass}
                    value={line.orderedQty}
                    disabled={!editable || pending}
                    onChange={(event) =>
                      setForm((current) => ({
                        ...current,
                        lines: current.lines.map((row, rowIndex) =>
                          rowIndex === index ? { ...row, orderedQty: event.target.value } : row,
                        ),
                      }))
                    }
                  />
                </Field>
                <Field id={`cost-${index}`} label="Unit cost (PHP)">
                  <input
                    id={`cost-${index}`}
                    inputMode="decimal"
                    className={controlClass}
                    value={line.unitCost}
                    disabled={!editable || pending}
                    onChange={(event) =>
                      setForm((current) => ({
                        ...current,
                        lines: current.lines.map((row, rowIndex) =>
                          rowIndex === index ? { ...row, unitCost: event.target.value } : row,
                        ),
                      }))
                    }
                  />
                </Field>
              </div>
              {editable && form.lines.length > 1 ? (
                <button
                  type="button"
                  className={buttonClass}
                  onClick={() =>
                    setForm((current) => ({
                      ...current,
                      lines: current.lines.filter((_, rowIndex) => rowIndex !== index),
                    }))
                  }
                >
                  Remove line
                </button>
              ) : null}
            </div>
          ))}
        </div>

        <ProblemAlert problem={problem} />
        {localError ? <p className="text-sm text-danger">{localError}</p> : null}
        {editable ? (
          <button type="submit" disabled={pending} className={primaryButtonClass}>
            {pending ? "Saving…" : purchaseOrderId ? "Save draft" : "Create draft PO"}
          </button>
        ) : (
          <p className="text-sm text-muted">
            {status && status !== "Draft"
              ? "Only draft purchase orders can be edited."
              : "Your role can view purchase orders but not edit them."}
          </p>
        )}
      </form>
    </SectionCard>
  );
}
