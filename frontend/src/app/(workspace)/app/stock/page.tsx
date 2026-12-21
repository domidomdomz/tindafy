import type { Metadata } from "next";
import { Placeholder } from "@/components/workspace/Placeholder";

export const metadata: Metadata = { title: "Stock" };

export default function StockPage() {
  return (
    <Placeholder
      title="Stock"
      body="On-hand quantities, low stock, and near-expiry lists will show here. Currency context stays PHP."
    />
  );
}
