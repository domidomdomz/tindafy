import type { Metadata } from "next";
import { Suspense } from "react";
import { TaskForm } from "@/components/crm/TaskForm";

export const metadata: Metadata = { title: "Follow-up task" };

export default async function TaskDetailPage({
  params,
}: {
  params: Promise<{ taskId: string }>;
}) {
  const { taskId } = await params;
  return (
    <Suspense fallback={<p className="text-sm text-muted">Loading…</p>}>
      <TaskForm taskId={taskId} />
    </Suspense>
  );
}
