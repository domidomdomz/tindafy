import type { Metadata } from "next";
import { SupplierForm } from "@/components/inventory/SupplierForm";

export const metadata: Metadata = { title: "New supplier" };

export default function NewSupplierPage() {
  return <SupplierForm />;
}
