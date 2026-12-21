import type { Metadata } from "next";
import { OrgSettingsForm } from "@/components/settings/OrgSettingsForm";

export const metadata: Metadata = { title: "Settings" };

export default function SettingsPage() {
  return <OrgSettingsForm />;
}
