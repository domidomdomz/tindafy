import type { Metadata } from "next";
import { PurchaseOrderForm } from "@/components/inventory/PurchaseOrderForm";

export const metadata: Metadata = { title: "New purchase order" };

export default function NewPurchaseOrderPage() {
  return <PurchaseOrderForm />;
}
