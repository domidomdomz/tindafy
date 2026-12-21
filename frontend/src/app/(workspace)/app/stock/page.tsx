import type { Metadata } from "next";
import { StockHub } from "@/components/inventory/StockHub";

export const metadata: Metadata = { title: "Stock" };

export default function StockPage() {
  return <StockHub />;
}
