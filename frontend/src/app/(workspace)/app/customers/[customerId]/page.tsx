import type { Metadata } from "next";
import { CustomerForm } from "@/components/crm/CustomerForm";

export const metadata: Metadata = { title: "Customer" };

export default async function CustomerDetailPage({
  params,
}: {
  params: Promise<{ customerId: string }>;
}) {
  const { customerId } = await params;
  return <CustomerForm customerId={customerId} />;
}
