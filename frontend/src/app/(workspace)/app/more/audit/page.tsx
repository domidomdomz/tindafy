import type { Metadata } from "next";
import { AuditLogPanel } from "@/components/audit/AuditLogPanel";

export const metadata: Metadata = { title: "Audit log" };

export default function AuditPage() {
  return <AuditLogPanel />;
}
