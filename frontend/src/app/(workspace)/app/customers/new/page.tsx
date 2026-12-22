import type { Metadata } from "next";
import { CustomerForm } from "@/components/crm/CustomerForm";

export const metadata: Metadata = { title: "New customer" };

export default function NewCustomerPage() {
  return <CustomerForm />;
}
