import type { Metadata } from "next";
import { Suspense } from "react";
import { TaskForm } from "@/components/crm/TaskForm";

export const metadata: Metadata = { title: "New follow-up task" };

export default function NewTaskPage() {
  return (
    <Suspense fallback={<p className="text-sm text-muted">Loading…</p>}>
      <TaskForm />
    </Suspense>
  );
}
