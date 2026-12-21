import type { Metadata } from "next";
import { PurchaseOrderForm } from "@/components/inventory/PurchaseOrderForm";

export const metadata: Metadata = { title: "Edit purchase order" };

export default async function EditPurchaseOrderPage({
  params,
}: {
  params: Promise<{ purchaseOrderId: string }>;
}) {
  const { purchaseOrderId } = await params;
  return <PurchaseOrderForm purchaseOrderId={purchaseOrderId} />;
}
