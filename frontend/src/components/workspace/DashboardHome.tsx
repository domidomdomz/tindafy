"use client";

import { formatMoney } from "@/lib/money";
import { useWorkspace } from "@/components/shell/workspace";

export function DashboardHome() {
  const { session } = useWorkspace();

  return (
    <section className="border border-line bg-panel p-4">
      <h1 className="text-2xl font-semibold tracking-tight">Dashboard</h1>
      <p className="mt-2 text-sm leading-6 text-muted">
        Today&apos;s counter is quiet until sales land. Amounts on this workspace are in Philippine
        pesos.
      </p>
      <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-3">
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Role</dt>
          <dd className="mt-1 font-medium">{session.role}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Branch</dt>
          <dd className="mt-1 font-medium">{session.branchId ? "Selected" : "Not selected"}</dd>
        </div>
        <div className="border border-line px-3 py-2">
          <dt className="text-xs uppercase tracking-wide text-muted">Open sales</dt>
          <dd className="mt-1 font-mono text-money">{formatMoney(0)}</dd>
        </div>
      </dl>
    </section>
  );
}
