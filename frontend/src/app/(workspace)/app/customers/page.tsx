import type { Metadata } from "next";
import { CustomerList } from "@/components/crm/CustomerList";

export const metadata: Metadata = { title: "Customers" };

export default function CustomersPage() {
  return <CustomerList />;
}
