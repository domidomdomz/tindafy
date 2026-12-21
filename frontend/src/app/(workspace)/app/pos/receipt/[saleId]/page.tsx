import type { Metadata } from "next";
import { ReceiptView } from "@/components/pos/ReceiptView";

export const metadata: Metadata = { title: "Receipt" };

export default async function ReceiptPage({
  params,
}: {
  params: Promise<{ saleId: string }>;
}) {
  const { saleId } = await params;
  return <ReceiptView saleId={saleId} />;
}
