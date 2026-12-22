import type { Metadata } from "next";
import { DemoOutboxPanel } from "@/components/demo/DemoOutboxPanel";

export const metadata: Metadata = { title: "Demo outbox" };

export default function DemoOutboxPage() {
  return <DemoOutboxPanel />;
}
