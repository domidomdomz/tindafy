import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isRecord,
  isText,
  nullableText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export const TASK_STATUSES = {
  Open: "Open",
  Completed: "Completed",
  Cancelled: "Cancelled",
} as const;

export type TaskStatus = (typeof TASK_STATUSES)[keyof typeof TASK_STATUSES];

export const TASK_TITLE_SUGGESTIONS = [
  "Courtesy follow-up",
  "Restock check",
  "Callback reminder",
] as const;

export type FollowUpTask = {
  id: string;
  customerId: string;
  customerName: string;
  title: string;
  notes: string | null;
  dueDate: string;
  status: string;
  createdByUserId: string;
  createdAt: string;
  updatedAt: string;
  completedAt: string | null;
};

export type CreateTaskWrite = {
  customerId: string;
  title: string;
  dueDate: string;
  notes?: string | null;
};

export type UpdateTaskWrite = {
  title: string;
  dueDate: string;
  status: string;
  notes?: string | null;
};

function isDueDate(value: unknown): value is string {
  return isText(value) && /^\d{4}-\d{2}-\d{2}$/.test(value);
}

export function parseTask(value: unknown): FollowUpTask | null {
  if (!isRecord(value)) return null;
  const notes = nullableText(value.notes);
  const completedAt =
    value.completedAt === null || value.completedAt === undefined
      ? null
      : parseInstant(value.completedAt);
  if (
    !isText(value.id) ||
    !isText(value.customerId) ||
    !isText(value.customerName) ||
    !isText(value.title) ||
    notes === undefined ||
    !isDueDate(value.dueDate) ||
    !isText(value.status) ||
    !isText(value.createdByUserId) ||
    !parseInstant(value.createdAt) ||
    !parseInstant(value.updatedAt) ||
    completedAt === undefined
  ) {
    return null;
  }
  return {
    id: value.id,
    customerId: value.customerId,
    customerName: value.customerName,
    title: value.title,
    notes,
    dueDate: value.dueDate,
    status: value.status,
    createdByUserId: value.createdByUserId,
    createdAt: value.createdAt as string,
    updatedAt: value.updatedAt as string,
    completedAt,
  };
}

export function parseTasks(value: unknown): FollowUpTask[] | null {
  if (!Array.isArray(value)) return null;
  const items: FollowUpTask[] = [];
  for (const item of value) {
    const parsed = parseTask(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export async function listTasks(
  options?: { status?: string; customerId?: string },
  fetchImpl?: FetchLike,
): Promise<FollowUpTask[]> {
  const params = new URLSearchParams();
  if (options?.status?.trim()) params.set("status", options.status.trim());
  if (options?.customerId?.trim()) params.set("customerId", options.customerId.trim());
  const query = params.toString();
  const path = query ? `/api/tasks?${query}` : "/api/tasks";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parseTasks(await readJson(response));
  if (!items) throw invalidShape("Invalid tasks", "invalid_tasks", response.status);
  return items;
}

export async function listCustomerTasks(
  customerId: string,
  fetchImpl?: FetchLike,
): Promise<FollowUpTask[]> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}/tasks`, {
    method: "GET",
  });
  const items = parseTasks(await readJson(response));
  if (!items) throw invalidShape("Invalid tasks", "invalid_tasks", response.status);
  return items;
}

export async function getTask(taskId: string, fetchImpl?: FetchLike): Promise<FollowUpTask> {
  const response = await apiRequest(fetchImpl, `/api/tasks/${taskId}`, { method: "GET" });
  const task = parseTask(await readJson(response));
  if (!task) throw invalidShape("Invalid task", "invalid_task", response.status);
  return task;
}

export async function createTask(
  input: CreateTaskWrite,
  fetchImpl?: FetchLike,
): Promise<FollowUpTask> {
  const response = await apiRequest(fetchImpl, "/api/tasks", { method: "POST", body: input });
  const task = parseTask(await readJson(response));
  if (!task) throw invalidShape("Invalid task", "invalid_task", response.status);
  return task;
}

export async function updateTask(
  taskId: string,
  input: UpdateTaskWrite,
  fetchImpl?: FetchLike,
): Promise<FollowUpTask> {
  const response = await apiRequest(fetchImpl, `/api/tasks/${taskId}`, {
    method: "PUT",
    body: input,
  });
  const task = parseTask(await readJson(response));
  if (!task) throw invalidShape("Invalid task", "invalid_task", response.status);
  return task;
}

export async function deleteTask(taskId: string, fetchImpl?: FetchLike): Promise<void> {
  const response = await apiRequest(fetchImpl, `/api/tasks/${taskId}`, { method: "DELETE" });
  if (response.status !== 204) {
    throw invalidShape("Invalid task delete", "invalid_task_delete", response.status);
  }
}
