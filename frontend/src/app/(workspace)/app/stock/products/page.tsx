import type { Metadata } from "next";
import { ProductList } from "@/components/inventory/ProductList";

export const metadata: Metadata = { title: "Catalog" };

export default function ProductsPage() {
  return <ProductList />;
}
