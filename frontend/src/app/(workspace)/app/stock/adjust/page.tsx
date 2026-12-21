import type { Metadata } from "next";
import { Suspense } from "react";
import { AdjustStockForm } from "@/components/inventory/AdjustStockForm";

export const metadata: Metadata = { title: "Adjust stock" };

export default function AdjustStockPage() {
  return (
    <Suspense fallback={<p className="text-sm text-muted">Loading adjust form…</p>}>
      <AdjustStockForm />
    </Suspense>
  );
}
