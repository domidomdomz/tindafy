import type { Metadata } from "next";
import { SupplierList } from "@/components/inventory/SupplierList";

export const metadata: Metadata = { title: "Suppliers" };

export default function SuppliersPage() {
  return <SupplierList />;
}
