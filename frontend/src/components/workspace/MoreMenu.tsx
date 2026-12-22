"use client";

import Link from "next/link";
import { useState } from "react";
import { useRouter } from "next/navigation";
import { errorMessage } from "@/lib/api/problem";
import { logout } from "@/lib/auth/client";
import { hasAuditAccess } from "@/lib/audit/access";
import { hasReportsAccess } from "@/lib/reports/access";
import { useWorkspace } from "@/components/shell/workspace";

export function MoreMenu() {
  const router = useRouter();
  const { session } = useWorkspace();
  const canReport = hasReportsAccess(session.role);
  const canAudit = hasAuditAccess(session.role);
  const [error, setError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  async function onLogout() {
    setPending(true);
    setError(null);
    try {
      await logout();
      router.replace("/login");
    } catch (caught) {
      setError(errorMessage(caught));
      setPending(false);
    }
  }

  return (
    <section className="border border-line bg-panel p-4">
      <h1 className="text-2xl font-semibold tracking-tight">More</h1>
      <p className="mt-2 text-sm leading-6 text-muted">
        Purchasing, follow-up tasks
        {canReport ? ", reports" : ""}
        {canAudit ? ", audit" : ""}, and shop setup.
      </p>
      <div className="mt-4 flex flex-col gap-3">
        {canReport ? (
          <Link
            href="/app/more/reports"
            className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
          >
            Reports
          </Link>
        ) : null}
        {canAudit ? (
          <Link
            href="/app/more/audit"
            className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
          >
            Audit log
          </Link>
        ) : null}
        <Link
          href="/app/more/tasks"
          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
        >
          Follow-up tasks
        </Link>
        <Link
          href="/app/more/suppliers"
          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
        >
          Suppliers
        </Link>
        <Link
          href="/app/more/purchase-orders"
          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
        >
          Purchase orders
        </Link>
        <Link
          href="/app/stock"
          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
        >
          Stock alerts
        </Link>
        <Link
          href="/app/settings"
          className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
        >
          Organization settings
        </Link>
        {session.isDemo ? (
          <Link
            href="/app/more/demo-outbox"
            className="inline-flex h-11 items-center border border-line px-3 text-sm font-medium"
          >
            Demo outbox
          </Link>
        ) : null}
        <button
          type="button"
          onClick={() => void onLogout()}
          disabled={pending}
          className="h-11 border border-line px-3 text-left text-sm font-medium disabled:opacity-60"
        >
          {pending ? "Signing out…" : "Sign out"}
        </button>
        {error ? <p className="text-sm text-danger">{error}</p> : null}
      </div>
    </section>
  );
}
