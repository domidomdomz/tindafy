"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import {
  EmptyState,
  Field,
  SectionCard,
  buttonClass,
  controlClass,
  primaryButtonClass,
} from "@/components/inventory/ui";
import { useWorkspace } from "@/components/shell/workspace";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { hasCrmAccess } from "@/lib/crm/access";
import { CustomerLoyaltyPanel } from "@/components/crm/CustomerLoyaltyPanel";
import { CustomerTasksPanel } from "@/components/crm/CustomerTasksPanel";
import {
  createCustomer,
  deleteCustomer,
  getCustomer,
  listCustomerSales,
  updateCustomer,
  type Customer,
  type CustomerSaleSummary,
  type CustomerWrite,
} from "@/lib/crm/customers";
import { loadOrgSettings } from "@/lib/org/client";
import { formatMoney } from "@/lib/money";

type FormState = {
  name: string;
  phone: string;
  notes: string;
  isActive: boolean;
};

function emptyForm(): FormState {
  return { name: "", phone: "", notes: "", isActive: true };
}

function fromCustomer(customer: Customer): FormState {
  return {
    name: customer.name,
    phone: customer.phone ?? "",
    notes: customer.notes ?? "",
    isActive: customer.isActive,
  };
}

function toWrite(form: FormState): CustomerWrite | string {
  if (!form.name.trim()) return "Name is required.";
  return {
    name: form.name.trim(),
    phone: form.phone.trim() || null,
    notes: form.notes.trim() || null,
    isActive: form.isActive,
  };
}

export function CustomerForm({ customerId }: { customerId?: string }) {
  const router = useRouter();
  const { session } = useWorkspace();
  const canMutate = hasCrmAccess(session.role);
  const [form, setForm] = useState<FormState>(emptyForm());
  const [sales, setSales] = useState<CustomerSaleSummary[]>([]);
  const [loyaltyEnabled, setLoyaltyEnabled] = useState(false);
  const [currencyCode, setCurrencyCode] = useState("PHP");
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    loadOrgSettings()
      .then((settings) => {
        if (!cancelled) {
          setLoyaltyEnabled(settings.loyaltyEnabled);
          setCurrencyCode(settings.currencyCode);
        }
      })
      .catch(() => {
        /* settings optional for customer form */
      });
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (!customerId) return;
    let cancelled = false;
    Promise.all([getCustomer(customerId), listCustomerSales(customerId)])
      .then(([customer, history]) => {
        if (!cancelled) {
          setForm(fromCustomer(customer));
          setSales(history);
        }
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [customerId]);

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
      const saved = customerId
        ? await updateCustomer(customerId, write)
        : await createCustomer(write);
      router.replace(`/app/customers/${saved.id}`);
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  async function onDeactivate() {
    if (!customerId || !canMutate) return;
    setPending(true);
    setProblem(null);
    setLocalError(null);
    setMessage(null);
    try {
      const result = await deleteCustomer(customerId);
      if (result) {
        setForm(fromCustomer(result));
        setMessage("Customer was deactivated because it is linked to sales.");
        setPending(false);
      } else {
        router.replace("/app/customers");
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
      <SectionCard title={customerId ? "Customer" : "New customer"}>
        <p className="mt-4 text-sm text-danger">{loadError}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard title={customerId ? "Customer" : "New customer"}>
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/customers" className={buttonClass}>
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
              {pending ? "Saving…" : customerId ? "Save customer" : "Create customer"}
            </button>
            {customerId ? (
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
          <p className="text-sm text-muted">Your role can view customers but not edit them.</p>
        )}
      </form>

      {customerId && loyaltyEnabled ? (
        <CustomerLoyaltyPanel
          customerId={customerId}
          canMutate={canMutate}
          currencyCode={currencyCode}
        />
      ) : null}

      {customerId ? <CustomerTasksPanel customerId={customerId} canMutate={canMutate} /> : null}

      {customerId ? (
        <div className="mt-8">
          <h3 className="text-sm font-semibold">Sale history</h3>
          {sales.length === 0 ? (
            <EmptyState>No linked sales yet.</EmptyState>
          ) : (
            <ul className="mt-3 divide-y divide-line border border-line">
              {sales.map((sale) => (
                <li key={sale.id} className="flex items-center justify-between gap-3 px-3 py-3 text-sm">
                  <div>
                    <p className="font-medium">{sale.status}</p>
                    <p className="text-xs text-muted">{new Date(sale.completedAt).toLocaleString()}</p>
                  </div>
                  <p className="font-mono text-money">{formatMoney(sale.grandTotal, currencyCode)}</p>
                </li>
              ))}
            </ul>
          )}
        </div>
      ) : null}
    </SectionCard>
  );
}
