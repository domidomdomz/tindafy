"use client";

import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { useEffect, useState } from "react";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import {
  Field,
  SectionCard,
  buttonClass,
  controlClass,
  primaryButtonClass,
} from "@/components/inventory/ui";
import { useWorkspace } from "@/components/shell/workspace";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { canDeleteCrmTasks, hasCrmAccess } from "@/lib/crm/access";
import { listCustomers, type Customer } from "@/lib/crm/customers";
import {
  TASK_STATUSES,
  TASK_TITLE_SUGGESTIONS,
  createTask,
  deleteTask,
  getTask,
  updateTask,
  type FollowUpTask,
} from "@/lib/crm/tasks";

type FormState = {
  customerId: string;
  title: string;
  dueDate: string;
  status: string;
  notes: string;
};

function todayIsoDate() {
  return new Date().toISOString().slice(0, 10);
}

function emptyForm(customerId?: string | null): FormState {
  return {
    customerId: customerId ?? "",
    title: "",
    dueDate: todayIsoDate(),
    status: TASK_STATUSES.Open,
    notes: "",
  };
}

function fromTask(task: FollowUpTask): FormState {
  return {
    customerId: task.customerId,
    title: task.title,
    dueDate: task.dueDate,
    status: task.status,
    notes: task.notes ?? "",
  };
}

export function TaskForm({ taskId }: { taskId?: string }) {
  const router = useRouter();
  const searchParams = useSearchParams();
  const prefCustomerId = searchParams.get("customerId");
  const { session } = useWorkspace();
  const canMutate = hasCrmAccess(session.role);
  const canDelete = canDeleteCrmTasks(session.role);
  const [form, setForm] = useState<FormState>(() => emptyForm(prefCustomerId));
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [localError, setLocalError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    listCustomers()
      .then((rows) => {
        if (!cancelled) setCustomers(rows.filter((c) => c.isActive));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    if (!taskId) return;
    let cancelled = false;
    getTask(taskId)
      .then((task) => {
        if (!cancelled) setForm(fromTask(task));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [taskId]);

  async function onSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!canMutate) return;
    if (!form.customerId) {
      setLocalError("Customer is required.");
      return;
    }
    if (!form.title.trim()) {
      setLocalError("Title is required.");
      return;
    }
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      const saved = taskId
        ? await updateTask(taskId, {
            title: form.title.trim(),
            dueDate: form.dueDate,
            status: form.status,
            notes: form.notes.trim() || null,
          })
        : await createTask({
            customerId: form.customerId,
            title: form.title.trim(),
            dueDate: form.dueDate,
            notes: form.notes.trim() || null,
          });
      router.replace(`/app/more/tasks/${saved.id}`);
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  async function onDelete() {
    if (!taskId || !canDelete) return;
    setPending(true);
    setProblem(null);
    setLocalError(null);
    try {
      await deleteTask(taskId);
      router.replace("/app/more/tasks");
      router.refresh();
    } catch (caught) {
      if (caught instanceof ApiProblemError) setProblem(caught.problem);
      else setLocalError(errorMessage(caught));
      setPending(false);
    }
  }

  if (loadError) {
    return (
      <SectionCard title={taskId ? "Follow-up task" : "New follow-up task"}>
        <p className="mt-4 text-sm text-danger">{loadError}</p>
      </SectionCard>
    );
  }

  return (
    <SectionCard title={taskId ? "Follow-up task" : "New follow-up task"}>
      <p className="mt-2 text-sm text-muted">
        Use retail reminders like restock checks or courtesy follow-ups. Do not write medical advice.
      </p>
      <div className="mt-4 flex flex-wrap gap-2">
        <Link href="/app/more/tasks" className={buttonClass}>
          Back
        </Link>
      </div>
      <form className="mt-4 grid gap-3" onSubmit={(event) => void onSubmit(event)}>
        <Field id="customerId" label="Customer" error={fieldError(problem, "customerId")}>
          <select
            id="customerId"
            className={controlClass}
            value={form.customerId}
            disabled={!canMutate || pending || Boolean(taskId)}
            onChange={(event) =>
              setForm((current) => ({ ...current, customerId: event.target.value }))
            }
          >
            <option value="">Select customer</option>
            {customers.map((customer) => (
              <option key={customer.id} value={customer.id}>
                {customer.name}
              </option>
            ))}
          </select>
        </Field>
        <Field id="title" label="Title" error={fieldError(problem, "title")}>
          <input
            id="title"
            className={controlClass}
            value={form.title}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, title: event.target.value }))}
          />
        </Field>
        {canMutate ? (
          <div className="flex flex-wrap gap-2">
            {TASK_TITLE_SUGGESTIONS.map((suggestion) => (
              <button
                key={suggestion}
                type="button"
                className={buttonClass}
                disabled={pending}
                onClick={() => setForm((current) => ({ ...current, title: suggestion }))}
              >
                {suggestion}
              </button>
            ))}
          </div>
        ) : null}
        <Field id="dueDate" label="Due date" error={fieldError(problem, "dueDate")}>
          <input
            id="dueDate"
            type="date"
            className={controlClass}
            value={form.dueDate}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, dueDate: event.target.value }))}
          />
        </Field>
        {taskId ? (
          <Field id="status" label="Status" error={fieldError(problem, "status")}>
            <select
              id="status"
              className={controlClass}
              value={form.status}
              disabled={!canMutate || pending}
              onChange={(event) => setForm((current) => ({ ...current, status: event.target.value }))}
            >
              <option value={TASK_STATUSES.Open}>Open</option>
              <option value={TASK_STATUSES.Completed}>Completed</option>
              <option value={TASK_STATUSES.Cancelled}>Cancelled</option>
            </select>
          </Field>
        ) : null}
        <Field id="notes" label="Notes" error={fieldError(problem, "notes")}>
          <textarea
            id="notes"
            className="min-h-24 w-full border border-line bg-panel px-3 py-2 text-base text-ink outline-none"
            value={form.notes}
            disabled={!canMutate || pending}
            onChange={(event) => setForm((current) => ({ ...current, notes: event.target.value }))}
          />
        </Field>
        <ProblemAlert problem={problem} />
        {localError ? <p className="text-sm text-danger">{localError}</p> : null}
        {canMutate ? (
          <div className="flex flex-wrap gap-2">
            <button type="submit" disabled={pending} className={primaryButtonClass}>
              {pending ? "Saving…" : taskId ? "Save task" : "Create task"}
            </button>
            {taskId && canDelete ? (
              <button
                type="button"
                disabled={pending}
                className={buttonClass}
                onClick={() => void onDelete()}
              >
                Delete
              </button>
            ) : null}
          </div>
        ) : (
          <p className="text-sm text-muted">Your role can view tasks but not edit them.</p>
        )}
      </form>
    </SectionCard>
  );
}
