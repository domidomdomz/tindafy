"use client";

import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { formatMoney } from "@/lib/money";
import {
  getSalesReport,
  type ReportPeriod,
  type SalesReport,
} from "@/lib/reports/client";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  SectionCard,
  buttonClass,
  primaryButtonClass,
} from "@/components/inventory/ui";

const PERIODS: { id: ReportPeriod; label: string }[] = [
  { id: "day", label: "Day" },
  { id: "week", label: "Week" },
  { id: "month", label: "Month" },
  { id: "custom", label: "Custom" },
];

export function SalesReportPanel() {
  const { session } = useWorkspace();
  const [period, setPeriod] = useState<ReportPeriod>("day");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [scopeBranch, setScopeBranch] = useState(Boolean(session.branchId));
  const [report, setReport] = useState<SalesReport | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const customReady = period !== "custom" || (Boolean(from) && Boolean(to));

  useEffect(() => {
    if (!customReady) {
      return;
    }

    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      setError(null);
      getSalesReport({
        period,
        from: period === "custom" ? from : undefined,
        to: period === "custom" ? to : undefined,
        branchId: scopeBranch ? session.branchId : null,
      })
        .then((rows) => {
          if (!cancelled) setReport(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) {
            setReport(null);
            setError(errorMessage(caught));
          }
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);

    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [period, from, to, scopeBranch, session.branchId, customReady]);

  return (
    <SectionCard
      title="Sales"
      body="On-screen totals only — no CSV or PDF export in v1. Ranges use UTC calendar days."
    >
      <div className="mt-4 flex flex-wrap gap-2">
        {PERIODS.map((item) => (
          <button
            key={item.id}
            type="button"
            className={period === item.id ? primaryButtonClass : buttonClass}
            onClick={() => setPeriod(item.id)}
          >
            {item.label}
          </button>
        ))}
      </div>

      {period === "custom" ? (
        <div className="mt-3 grid gap-3 sm:grid-cols-2">
          <label className="text-sm">
            <span className="text-muted">From</span>
            <input
              type="date"
              className="mt-1 h-11 w-full border border-line bg-panel px-3"
              value={from}
              onChange={(event) => setFrom(event.target.value)}
            />
          </label>
          <label className="text-sm">
            <span className="text-muted">To</span>
            <input
              type="date"
              className="mt-1 h-11 w-full border border-line bg-panel px-3"
              value={to}
              onChange={(event) => setTo(event.target.value)}
            />
          </label>
        </div>
      ) : null}

      <label className="mt-3 flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={scopeBranch}
          disabled={!session.branchId}
          onChange={(event) => setScopeBranch(event.target.checked)}
        />
        Limit to selected branch
      </label>

      {!customReady ? (
        <EmptyState>Choose a from and to date for the custom range.</EmptyState>
      ) : null}
      {customReady && loading ? <EmptyState>Loading sales…</EmptyState> : null}
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}

      {report && customReady ? (
        <div className="mt-4 space-y-3">
          <dl className="grid gap-3 text-sm sm:grid-cols-2">
            <div className="border border-line px-3 py-2">
              <dt className="text-xs uppercase tracking-wide text-muted">Sales total</dt>
              <dd className="mt-1 font-mono text-money">{formatMoney(report.salesTotal)}</dd>
            </div>
            <div className="border border-line px-3 py-2">
              <dt className="text-xs uppercase tracking-wide text-muted">Tickets</dt>
              <dd className="mt-1 font-medium">{report.ticketCount}</dd>
            </div>
          </dl>

          {report.sales.length === 0 ? (
            <EmptyState>No completed sales for this period.</EmptyState>
          ) : (
            <ul className="divide-y divide-line border border-line">
              {report.sales.map((sale) => (
                <li key={sale.id} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                  <div>
                    <p className="font-medium">{new Date(sale.completedAt).toLocaleString()}</p>
                    <p className="text-xs text-muted">{sale.id.slice(0, 8)}…</p>
                  </div>
                  <p className="font-mono text-money">{formatMoney(sale.grandTotal)}</p>
                </li>
              ))}
            </ul>
          )}
        </div>
      ) : null}
    </SectionCard>
  );
}
