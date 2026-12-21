"use client";

import { createContext, useContext } from "react";
import type { AuthSession } from "@/lib/auth/client";

export type WorkspaceValue = {
  session: AuthSession;
  setSession: (session: AuthSession) => void;
  accent: string;
  setAccent: (accent: string) => void;
};

const WorkspaceContext = createContext<WorkspaceValue | null>(null);

export function WorkspaceProvider({
  value,
  children,
}: {
  value: WorkspaceValue;
  children: React.ReactNode;
}) {
  return <WorkspaceContext.Provider value={value}>{children}</WorkspaceContext.Provider>;
}

export function useWorkspace(): WorkspaceValue {
  const value = useContext(WorkspaceContext);
  if (!value) {
    throw new Error("Workspace session is only available inside the app shell.");
  }
  return value;
}
