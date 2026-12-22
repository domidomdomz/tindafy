"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { formatMoney } from "@/lib/money";
import { hasReportsAccess } from "@/lib/reports/access";
import { getDashboardKpis, type DashboardKpis } from "@/lib/reports/client";
import { useWorkspace } from "@/components/shell/workspace";

export function DashboardHome() {
  const { session } = useWorkspace();
  const canReport = hasReportsAccess(session.role);
  const [kpis, setKpis] = useState<DashboardKpis | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(canReport);

  useEffect(() => {
    if (!canReport) return;
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      setError(null);
      getDashboardKpis(session.branchId)
        .then((rows) => {
          if (!cancelled) setKpis(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) setError(errorMessage(caught));
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [canReport, session.branchId]);

  return (
    <section className="border border-line bg-panel p-4">
      <h1 className="text-2xl font-semibold tracking-tight">Dashboard</h1>
      <p className="mt-2 text-sm leading-6 text-muted">
        {canReport
          ? session.branchId
            ? "KPIs for the selected branch. Switch branch or open Reports for rollups and ranges."
            : "All-branch rollup. Select a branch to scope KPIs, or open Reports for filters."
          : "Today’s counter is quiet until sales land. Amounts on this workspace are in Philippine pesos."}
      </p>

      <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-3">
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Role</dt>
          <dd className="mt-1 font-medium">{session.role}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Branch</dt>
          <dd className="mt-1 font-medium">{session.branchId ? "Selected" : "All branches"}</dd>
        </div>
        {!canReport ? (
          <div className="border border-line px-3 py-2">
            <dt className="text-xs uppercase tracking-wide text-muted">Open sales</dt>
            <dd className="mt-1 font-mono text-money">{formatMoney(0)}</dd>
          </div>
        ) : null}
      </dl>

      {canReport ? (
        <div className="mt-4">
          {loading ? <p className="text-sm text-muted">Loading KPIs…</p> : null}
          {error ? <p className="text-sm text-danger">{error}</p> : null}
          {kpis ? (
            <dl className="grid gap-3 text-sm sm:grid-cols-2 lg:grid-cols-5">
              <Kpi label="Sales today" value={formatMoney(kpis.salesTotalToday)} money />
              <Kpi label="Tickets today" value={String(kpis.ticketCountToday)} />
              <Kpi label="Low stock" value={String(kpis.lowStockCount)} />
              <Kpi label="Near expiry" value={String(kpis.nearExpiryCount)} />
              <Kpi label="Open tasks" value={String(kpis.openTaskCount)} />
            </dl>
          ) : null}
          <p className="mt-4">
            <Link
              href="/app/more/reports"
              className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
            >
              Open reports
            </Link>
          </p>
        </div>
      ) : null}
    </section>
  );
}

function Kpi({ label, value, money }: { label: string; value: string; money?: boolean }) {
  return (
    <div className="border border-line px-3 py-2">
      <dt className="text-xs uppercase tracking-wide text-muted">{label}</dt>
      <dd className={`mt-1 font-medium ${money ? "font-mono text-money" : ""}`}>{value}</dd>
    </div>
  );
}
