"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import {
  EmptyState,
  SectionCard,
  buttonClass,
  formatQty,
  primaryButtonClass,
} from "@/components/inventory/ui";
import { useWorkspace } from "@/components/shell/workspace";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { formatMoney } from "@/lib/money";
import { hasPosAccess } from "@/lib/pos/access";
import { getOperationalReceipt, type OperationalReceipt } from "@/lib/pos/sales";

export function ReceiptView({ saleId }: { saleId: string }) {
  const { session } = useWorkspace();
  const canUsePos = hasPosAccess(session.role);
  const [receipt, setReceipt] = useState<OperationalReceipt | null>(null);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [loading, setLoading] = useState(canUsePos);

  useEffect(() => {
    if (!canUsePos) return;
    let cancelled = false;
    getOperationalReceipt(saleId)
      .then((payload) => {
        if (!cancelled) setReceipt(payload);
      })
      .catch((caught: unknown) => {
        if (cancelled) return;
        if (caught instanceof ApiProblemError) setProblem(caught.problem);
        else setLocalError(errorMessage(caught));
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [saleId, canUsePos]);

  if (!canUsePos) {
    return (
      <SectionCard title="Receipt" body="Inventory role cannot open POS receipts.">
        <Link href="/app" className={`${buttonClass} mt-4 inline-flex`}>
          Back to dashboard
        </Link>
      </SectionCard>
    );
  }

  return (
    <SectionCard title="Operational receipt" body="Store record only — not a BIR OR/SI.">
      <div className="mt-4 flex flex-wrap gap-2 print:hidden">
        <Link href="/app/pos" className={primaryButtonClass}>
          New sale
        </Link>
        <button type="button" className={buttonClass} onClick={() => window.print()}>
          Print
        </button>
      </div>

      {loading ? <EmptyState>Loading receipt…</EmptyState> : null}
      {problem ? (
        <div className="mt-4">
          <ProblemAlert problem={problem} />
        </div>
      ) : null}
      {localError ? <p className="mt-4 text-sm text-danger">{localError}</p> : null}

      {receipt ? (
        <article className="mt-4 border border-line bg-paper p-4 text-sm">
          <header className="space-y-1 text-center">
            <p className="text-lg font-semibold">{receipt.organizationName}</p>
            {receipt.organizationAddress ? (
              <p className="text-muted">{receipt.organizationAddress}</p>
            ) : null}
            {receipt.receiptHeader ? <p className="text-muted">{receipt.receiptHeader}</p> : null}
            <p className="text-xs uppercase tracking-wide text-muted">{receipt.documentKind}</p>
          </header>

          <p className="mt-3 border border-line bg-panel px-3 py-2 text-xs leading-5 text-muted">
            {receipt.disclaimer}
          </p>

          <dl className="mt-4 grid gap-1 text-xs text-muted">
            <div className="flex justify-between gap-3">
              <dt>Branch</dt>
              <dd>
                {receipt.branchName} ({receipt.branchCode})
              </dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt>Cashier</dt>
              <dd className="truncate">{receipt.cashierEmail || "—"}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt>Completed</dt>
              <dd>{new Date(receipt.completedAt).toLocaleString("en-PH")}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt>Status</dt>
              <dd>{receipt.status}</dd>
            </div>
          </dl>

          <ul className="mt-4 divide-y divide-line border-y border-line">
            {receipt.lines.map((line) => (
              <li key={line.lineNumber} className="flex items-start justify-between gap-3 py-2">
                <div className="min-w-0">
                  <p className="font-medium">{line.productName}</p>
                  <p className="text-xs text-muted">
                    {line.sku} · {formatQty(line.quantity)} ×{" "}
                    {formatMoney(line.unitPrice, receipt.currencyCode)}
                    {line.isTaxable ? ` · ${receipt.taxLabel}` : ""}
                  </p>
                </div>
                <p className="shrink-0 font-mono text-money">
                  {formatMoney(line.lineTotal, receipt.currencyCode)}
                </p>
              </li>
            ))}
          </ul>

          <dl className="mt-3 space-y-1">
            <div className="flex justify-between gap-3">
              <dt className="text-muted">Subtotal</dt>
              <dd className="font-mono">{formatMoney(receipt.subtotal, receipt.currencyCode)}</dd>
            </div>
            <div className="flex justify-between gap-3">
              <dt className="text-muted">
                {receipt.taxLabel} ({receipt.taxPercent}%)
              </dt>
              <dd className="font-mono">{formatMoney(receipt.taxTotal, receipt.currencyCode)}</dd>
            </div>
            <div className="flex justify-between gap-3 text-base font-semibold">
              <dt>Total</dt>
              <dd className="font-mono text-money">
                {formatMoney(receipt.grandTotal, receipt.currencyCode)}
              </dd>
            </div>
          </dl>

          <ul className="mt-3 space-y-1 border-t border-line pt-3">
            {receipt.payments.map((payment, index) => (
              <li key={`${payment.method}-${index}`} className="flex justify-between gap-3">
                <span className="text-muted">{payment.method}</span>
                <span className="font-mono">
                  {formatMoney(payment.amount, receipt.currencyCode)}
                </span>
              </li>
            ))}
          </ul>

          {receipt.receiptFooter ? (
            <p className="mt-4 text-center text-muted">{receipt.receiptFooter}</p>
          ) : null}
        </article>
      ) : null}
    </SectionCard>
  );
}
