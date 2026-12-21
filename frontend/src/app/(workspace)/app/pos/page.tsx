import type { Metadata } from "next";
import { PosCheckout } from "@/components/pos/PosCheckout";

export const metadata: Metadata = { title: "POS" };

export default function PosPage() {
  return <PosCheckout />;
}
