"use client";

import { useState } from "react";
import { hasReportsAccess } from "@/lib/reports/access";
import { useWorkspace } from "@/components/shell/workspace";
import { InventoryReportPanel } from "@/components/reports/InventoryReportPanel";
import { SalesReportPanel } from "@/components/reports/SalesReportPanel";
import { buttonClass, primaryButtonClass } from "@/components/inventory/ui";

type Tab = "sales" | "inventory";

export function ReportsHome() {
  const { session } = useWorkspace();
  const [tab, setTab] = useState<Tab>("sales");

  if (!hasReportsAccess(session.role)) {
    return (
      <section className="border border-line bg-panel p-4">
        <h1 className="text-2xl font-semibold tracking-tight">Reports</h1>
        <p className="mt-2 text-sm leading-6 text-muted">
          Sales and inventory reports are available to Owner and Manager roles.
        </p>
      </section>
    );
  }

  return (
    <section className="space-y-4">
      <div className="border border-line bg-panel p-4">
        <h1 className="text-2xl font-semibold tracking-tight">Reports</h1>
        <p className="mt-2 text-sm leading-6 text-muted">
          Sales ranges and inventory alerts with optional branch rollup. On-screen only.
        </p>
        <div className="mt-3 flex flex-wrap gap-2">
          <button
            type="button"
            className={tab === "sales" ? primaryButtonClass : buttonClass}
            onClick={() => setTab("sales")}
          >
            Sales
          </button>
          <button
            type="button"
            className={tab === "inventory" ? primaryButtonClass : buttonClass}
            onClick={() => setTab("inventory")}
          >
            Inventory
          </button>
        </div>
      </div>
      {tab === "sales" ? <SalesReportPanel /> : <InventoryReportPanel />}
    </section>
  );
}
