import type { Metadata } from "next";
import { Placeholder } from "@/components/workspace/Placeholder";

export const metadata: Metadata = { title: "POS" };

export default function PosPage() {
  return (
    <Placeholder
      title="POS"
      body="Checkout lands in a later phase. This counter is ready for a 390px phone and a desktop sidebar."
    />
  );
}
