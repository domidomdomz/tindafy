"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { hasInventoryAccess } from "@/lib/inventory/access";
import {
  createSupplier,
  deleteSupplier,
  getSupplier,
  updateSupplier,
  type Supplier,
  type SupplierWrite,
} from "@/lib/inventory/suppliers";
import { useWorkspace } from "@/components/shell/workspace";
import { Field, SectionCard, buttonClass, controlClass, primaryButtonClass } from "./ui";

type FormState = {
  name: string;
  phone: string;
  email: string;
  address: string;
  notes: string;
  isActive: boolean;
};

function emptyForm(): FormState {
  return { name: "", phone: "", email: "", address: "", notes: "", isActive: true };
}

function fromSupplier(supplier: Supplier): FormState {
  return {
    name: supplier.name,
    phone: supplier.phone ?? "",
    email: supplier.email ?? "",
    address: supplier.address ?? "",
    notes: supplier.notes ?? "",
    isActive: supplier.isActive,
  };
}

function toWrite(form: FormState): SupplierWrite | string {
  if (!form.name.trim()) return "Name is required.";
  return {
    name: form.name.trim(),
    phone: form.phone.trim() || null,
    email: form.email.trim() || null,
    address: form.address.trim() || null,
    notes: form.notes.trim() || null,
    isActive: form.isActive,
  };
}

export function SupplierForm({ supplierId }: { supplierId?: string }) {
  const router = useRouter();
  const { session } = useWorkspace();
  const canMutate = hasInventoryAccess(session.role);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!supplierId) return;
    let cancelled = false;
    getSupplier(supplierId)
      .then((supplier) => {
        if (!cancelled) setForm(fromSupplier(supplier));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [supplierId]);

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
      const saved = supplierId
        ? await updateSupplier(supplierId, write)
        : await createSupplier(write);
      router.replace(`/app/more/suppliers/${saved.id}`);
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  async function onDeactivate() {
    if (!supplierId || !canMutate) return;
    setPending(true);
    setProblem(null);
    setLocalError(null);
    setMessage(null);
    try {
      const result = await deleteSupplier(supplierId);
      if (result) {
        setForm(fromSupplier(result));
        setMessage("Supplier was deactivated because it is referenced by purchase orders.");
        setPending(false);
      } else {
        router.replace("/app/more/suppliers");
        router.refresh();
      }
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  if (loadError) {
    return (
      <SectionCard title={supplierId ? "Supplier" : "New supplier"}>
        <p className="mt-4 text-sm text-danger">{loadError}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard title={supplierId ? "Supplier" : "New supplier"}>
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href={supplierId ? "/app/more/suppliers" : "/app/more/suppliers"} className={buttonClass}>
          Back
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
        <Field id="phone" label="Phone" error={fieldError(problem, "phone")}>
          <input
            id="phone"
            className={controlClass}
            value={form.phone}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, phone: event.target.value }))}
          />
        </Field>
        <Field id="email" label="Email" error={fieldError(problem, "email")}>
          <input
            id="email"
            type="email"
            className={controlClass}
            value={form.email}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, email: event.target.value }))}
          />
        </Field>
        <Field id="address" label="Address" error={fieldError(problem, "address")}>
          <input
            id="address"
            className={controlClass}
            value={form.address}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, address: event.target.value }))}
          />
        </Field>
        <Field id="notes" label="Notes" error={fieldError(problem, "notes")}>
          <textarea
            id="notes"
            className="min-h-24 w-full border border-line bg-panel px-3 py-2 text-base text-ink outline-none"
            value={form.notes}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, notes: event.target.value }))}
          />
        </Field>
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
        {message ? <p className="text-sm text-muted">{message}</p> : null}
        {canMutate ? (
          <div className="flex flex-wrap gap-2">
            <button type="submit" disabled={pending} className={primaryButtonClass}>
              {pending ? "Saving…" : supplierId ? "Save supplier" : "Create supplier"}
            </button>
            {supplierId ? (
              <button
                type="button"
                disabled={pending}
                className={buttonClass}
                onClick={() => void onDeactivate()}
              >
                Delete / deactivate
              </button>
            ) : null}
          </div>
        ) : (
          <p className="text-sm text-muted">Your role can view suppliers but not edit them.</p>
        )}
      </form>
    </SectionCard>
  );
}
