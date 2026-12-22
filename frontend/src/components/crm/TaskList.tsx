"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { errorMessage } from "@/lib/api/problem";
import { canDeleteCrmTasks, hasCrmAccess } from "@/lib/crm/access";
import {
  TASK_STATUSES,
  deleteTask,
  listTasks,
  updateTask,
  type FollowUpTask,
} from "@/lib/crm/tasks";
import { useWorkspace } from "@/components/shell/workspace";
import {
  EmptyState,
  SectionCard,
  buttonClass,
  primaryButtonClass,
} from "@/components/inventory/ui";

type StatusFilter = "Open" | "Completed" | "All";

export function TaskList() {
  const { session } = useWorkspace();
  const canMutate = hasCrmAccess(session.role);
  const canDelete = canDeleteCrmTasks(session.role);
  const [filter, setFilter] = useState<StatusFilter>("Open");
  const [items, setItems] = useState<FollowUpTask[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [pendingId, setPendingId] = useState<string | null>(null);

  async function refresh() {
    setLoading(true);
    setError(null);
    try {
      setItems(await listTasks(filter === "All" ? undefined : { status: filter }));
    } catch (caught: unknown) {
      setError(errorMessage(caught));
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    let cancelled = false;
    const handle = window.setTimeout(() => {
      setLoading(true);
      setError(null);
      listTasks(filter === "All" ? undefined : { status: filter })
        .then((rows) => {
          if (!cancelled) setItems(rows);
        })
        .catch((caught: unknown) => {
          if (!cancelled) setError(errorMessage(caught));
        })
        .finally(() => {
          if (!cancelled) setLoading(false);
        });
    }, 0);
    return () => {
      cancelled = true;
      window.clearTimeout(handle);
    };
  }, [filter]);

  async function onComplete(task: FollowUpTask) {
    if (!canMutate) return;
    setPendingId(task.id);
    setError(null);
    try {
      await updateTask(task.id, {
        title: task.title,
        dueDate: task.dueDate,
        status: TASK_STATUSES.Completed,
        notes: task.notes,
      });
      await refresh();
    } catch (caught: unknown) {
      setError(errorMessage(caught));
    } finally {
      setPendingId(null);
    }
  }

  async function onDelete(taskId: string) {
    if (!canDelete) return;
    setPendingId(taskId);
    setError(null);
    try {
      await deleteTask(taskId);
      await refresh();
    } catch (caught: unknown) {
      setError(errorMessage(caught));
    } finally {
      setPendingId(null);
    }
  }

  return (
    <SectionCard
      title="Follow-up tasks"
      body="Retail reminders linked to customers — not medical advice."
    >
      <div className="mt-4 flex flex-wrap gap-2">
        {canMutate ? (
          <Link href="/app/more/tasks/new" className={primaryButtonClass}>
            New task
          </Link>
        ) : null}
        {(["Open", "Completed", "All"] as const).map((value) => (
          <button
            key={value}
            type="button"
            className={filter === value ? primaryButtonClass : buttonClass}
            onClick={() => setFilter(value)}
          >
            {value}
          </button>
        ))}
      </div>
      {error ? <p className="mt-4 text-sm text-danger">{error}</p> : null}
      {loading ? <EmptyState>Loading tasks…</EmptyState> : null}
      {!loading && !error && items.length === 0 ? <EmptyState>No tasks match.</EmptyState> : null}
      {!loading && items.length > 0 ? (
        <ul className="mt-4 divide-y divide-line border border-line">
          {items.map((item) => (
            <li key={item.id} className="px-3 py-3 text-sm">
              <div className="flex items-start justify-between gap-3">
                <Link href={`/app/more/tasks/${item.id}`} className="min-w-0 flex-1">
                  <p className="truncate font-medium">{item.title}</p>
                  <p className="text-xs text-muted">
                    {item.customerName} · due {item.dueDate} · {item.status}
                  </p>
                </Link>
                <div className="flex shrink-0 flex-col gap-2">
                  {canMutate && item.status === TASK_STATUSES.Open ? (
                    <button
                      type="button"
                      className={buttonClass}
                      disabled={pendingId === item.id}
                      onClick={() => void onComplete(item)}
                    >
                      Complete
                    </button>
                  ) : null}
                  {canDelete ? (
                    <button
                      type="button"
                      className={buttonClass}
                      disabled={pendingId === item.id}
                      onClick={() => void onDelete(item.id)}
                    >
                      Delete
                    </button>
                  ) : null}
                </div>
              </div>
            </li>
          ))}
        </ul>
      ) : null}
    </SectionCard>
  );
}
