import type { Metadata } from "next";
import { MoreMenu } from "@/components/workspace/MoreMenu";

export const metadata: Metadata = { title: "More" };

export default function MorePage() {
  return <MoreMenu />;
}
