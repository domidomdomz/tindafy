"use client";

import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { buttonClass, controlClass, primaryButtonClass } from "@/components/inventory/ui";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { listCustomers, type Customer } from "@/lib/crm/customers";
import { formatMoney } from "@/lib/money";
import { newClientSaleId } from "@/lib/pos/offline-runtime";
import { PAYMENT_METHODS, type PaymentMethod } from "@/lib/pos/payments";
import { completeSale, type CompleteSaleLineInput } from "@/lib/pos/sales";

function methodLabel(method: PaymentMethod): string {
  if (method === "BankTransfer") return "Bank transfer";
  return method;
}

export function PaySheet({
  open,
  grandTotal,
  currencyCode,
  taxLabel,
  taxTotal,
  lines,
  branchId,
  online,
  onClose,
  onCompleted,
  onQueued,
}: {
  open: boolean;
  grandTotal: number;
  currencyCode: string;
  taxLabel: string;
  taxTotal: number;
  lines: CompleteSaleLineInput[];
  branchId: string;
  online: boolean;
  onClose: () => void;
  onCompleted: (saleId: string) => void;
  onQueued: (input: {
    saleId: string;
    branchId: string;
    customerId?: string | null;
    lines: CompleteSaleLineInput[];
    payments: { method: string; amount: number }[];
  }) => Promise<void>;
}) {
  const [method, setMethod] = useState<PaymentMethod>("Cash");
  const [customerId, setCustomerId] = useState("");
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [customerError, setCustomerError] = useState<string | null>(null);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    if (!open) return;
    let cancelled = false;
    listCustomers()
      .then((rows) => {
        if (!cancelled) setCustomers(rows.filter((row) => row.isActive));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setCustomerError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [open]);

  if (!open) return null;

  async function onConfirm() {
    if (lines.length === 0 || grandTotal <= 0) {
      setLocalError("Cart is empty.");
      return;
    }
    setPending(true);
    setProblem(null);
    setLocalError(null);

    const payments = [{ method, amount: grandTotal }];
    const linkedCustomerId = customerId || null;

    if (!online) {
      try {
        const saleId = newClientSaleId();
        await onQueued({
          saleId,
          branchId,
          customerId: linkedCustomerId,
          lines,
          payments,
        });
      } catch (caught) {
        setLocalError(errorMessage(caught));
        setPending(false);
      }
      return;
    }

    try {
      const sale = await completeSale({
        customerId: linkedCustomerId,
        lines,
        payments,
      });
      onCompleted(sale.id);
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  return (
    <div className="fixed inset-0 z-40 flex items-end justify-center bg-stall/50 p-0 sm:items-center sm:p-4">
      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby="pay-sheet-title"
        className="max-h-[90dvh] w-full max-w-md overflow-y-auto border border-line bg-panel p-4 shadow-lg"
      >
        <div className="flex items-start justify-between gap-3">
          <div>
            <h2 id="pay-sheet-title" className="text-xl font-semibold tracking-tight">
              Take payment
            </h2>
            <p className="mt-1 text-sm text-muted">
              {online
                ? "Manual recording only — no live PSP."
                : "Offline — this sale will queue until you reconnect."}
            </p>
          </div>
          <button type="button" className={buttonClass} onClick={onClose} disabled={pending}>
            Close
          </button>
        </div>

        <dl className="mt-4 space-y-2 text-sm">
          {taxTotal > 0 ? (
            <div className="flex justify-between gap-3">
              <dt className="text-muted">{taxLabel}</dt>
              <dd className="font-mono text-money">{formatMoney(taxTotal, currencyCode)}</dd>
            </div>
          ) : null}
          <div className="flex justify-between gap-3 text-base font-semibold">
            <dt>Total due</dt>
            <dd className="font-mono text-money">{formatMoney(grandTotal, currencyCode)}</dd>
          </div>
        </dl>

        <div className="mt-4">
          <label htmlFor="pay-customer" className="mb-1 block text-sm font-medium">
            Customer (optional)
          </label>
          <select
            id="pay-customer"
            className={controlClass}
            value={customerId}
            onChange={(event) => setCustomerId(event.target.value)}
            disabled={pending}
          >
            <option value="">Walk-in / no customer</option>
            {customers.map((customer) => (
              <option key={customer.id} value={customer.id}>
                {customer.name}
                {customer.phone ? ` · ${customer.phone}` : ""}
              </option>
            ))}
          </select>
          {customerError ? <p className="mt-1 text-xs text-muted">{customerError}</p> : null}
        </div>

        <fieldset className="mt-4">
          <legend className="mb-2 text-sm font-medium">Payment method</legend>
          <div className="grid grid-cols-2 gap-2">
            {PAYMENT_METHODS.map((option) => {
              const selected = method === option;
              return (
                <button
                  key={option}
                  type="button"
                  className={`${buttonClass} ${selected ? "border-stall bg-stall text-stall-ink" : ""}`}
                  aria-pressed={selected}
                  onClick={() => setMethod(option)}
                  disabled={pending}
                >
                  {methodLabel(option)}
                </button>
              );
            })}
          </div>
        </fieldset>

        <div className="mt-4">
          <label htmlFor="pay-amount" className="mb-1 block text-sm font-medium">
            Amount
          </label>
          <input
            id="pay-amount"
            className={controlClass}
            value={formatMoney(grandTotal, currencyCode)}
            readOnly
            aria-readonly="true"
          />
        </div>

        {problem ? (
          <div className="mt-4">
            <ProblemAlert problem={problem} />
          </div>
        ) : null}
        {localError ? <p className="mt-4 text-sm text-danger">{localError}</p> : null}

        <button
          type="button"
          className={`${primaryButtonClass} mt-4 w-full`}
          onClick={() => void onConfirm()}
          disabled={pending || lines.length === 0}
        >
          {pending
            ? online
              ? "Completing…"
              : "Queuing…"
            : online
              ? `Complete · ${formatMoney(grandTotal, currencyCode)}`
              : `Queue offline · ${formatMoney(grandTotal, currencyCode)}`}
        </button>
      </div>
    </div>
  );
}
