import type { Metadata } from "next";
import { SupplierForm } from "@/components/inventory/SupplierForm";

export const metadata: Metadata = { title: "Supplier" };

export default async function SupplierPage({
  params,
}: {
  params: Promise<{ supplierId: string }>;
}) {
  const { supplierId } = await params;
  return <SupplierForm supplierId={supplierId} />;
}
