import type { Metadata } from "next";
import { Placeholder } from "@/components/workspace/Placeholder";

export const metadata: Metadata = { title: "Customers" };

export default function CustomersPage() {
  return (
    <Placeholder
      title="Customers"
      body="Customer records and loyalty will show here. The tab is wired into the mobile and desktop navigation."
    />
  );
}
