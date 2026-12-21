import type { Metadata } from "next";
import { PurchaseOrderDetail } from "@/components/inventory/PurchaseOrderDetail";

export const metadata: Metadata = { title: "Purchase order" };

export default async function PurchaseOrderPage({
  params,
}: {
  params: Promise<{ purchaseOrderId: string }>;
}) {
  const { purchaseOrderId } = await params;
  return <PurchaseOrderDetail purchaseOrderId={purchaseOrderId} />;
}
