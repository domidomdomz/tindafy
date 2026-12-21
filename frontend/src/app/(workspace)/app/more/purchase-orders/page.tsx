import type { Metadata } from "next";
import { PurchaseOrderList } from "@/components/inventory/PurchaseOrderList";

export const metadata: Metadata = { title: "Purchase orders" };

export default function PurchaseOrdersPage() {
  return <PurchaseOrderList />;
}
