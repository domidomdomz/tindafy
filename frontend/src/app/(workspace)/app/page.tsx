import type { Metadata } from "next";
import { DashboardHome } from "@/components/workspace/DashboardHome";

export const metadata: Metadata = { title: "Dashboard" };

export default function DashboardPage() {
  return <DashboardHome />;
}
