import { WorkspaceGate } from "@/components/shell/WorkspaceGate";

export default function WorkspaceLayout({ children }: { children: React.ReactNode }) {
  return <WorkspaceGate>{children}</WorkspaceGate>;
}
