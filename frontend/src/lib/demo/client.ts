import { apiRequest, isRecord, type FetchLike } from "@/lib/api/http";
import { ApiProblemError, readProblem } from "@/lib/api/problem";

export type DemoSummary = {
  organizationName: string;
  branchCount: number;
  productCount: number;
  customerCount: number;
  openTaskCount: number;
};

export type DemoOutboxMessage = {
  id: string;
  toAddress: string;
  subject: string;
  bodyHtml: string;
  bodyText: string | null;
  createdAt: string;
};

function isId(value: unknown): value is string {
  return typeof value === "string" && value.length > 0;
}

export function parseDemoSummary(value: unknown): DemoSummary | null {
  if (!isRecord(value)) return null;
  if (typeof value.organizationName !== "string") return null;
  if (typeof value.branchCount !== "number") return null;
  if (typeof value.productCount !== "number") return null;
  if (typeof value.customerCount !== "number") return null;
  if (typeof value.openTaskCount !== "number") return null;
  return {
    organizationName: value.organizationName,
    branchCount: value.branchCount,
    productCount: value.productCount,
    customerCount: value.customerCount,
    openTaskCount: value.openTaskCount,
  };
}

export function parseDemoOutboxMessage(value: unknown): DemoOutboxMessage | null {
  if (!isRecord(value)) return null;
  if (!isId(value.id) || !isId(value.toAddress) || !isId(value.subject)) return null;
  if (typeof value.bodyHtml !== "string") return null;
  if (!(value.bodyText === null || typeof value.bodyText === "string")) return null;
  if (typeof value.createdAt !== "string") return null;
  return {
    id: value.id,
    toAddress: value.toAddress,
    subject: value.subject,
    bodyHtml: value.bodyHtml,
    bodyText: value.bodyText,
    createdAt: value.createdAt,
  };
}

export async function loadDemoSummary(fetchImpl?: FetchLike): Promise<DemoSummary> {
  const response = await apiRequest(fetchImpl, "/api/demo/summary", { method: "GET" });
  if (!response.ok) throw new ApiProblemError(await readProblem(response));
  const payload: unknown = await response.json();
  const summary = parseDemoSummary(payload);
  if (!summary) {
    throw new ApiProblemError({
      title: "Invalid demo summary",
      status: response.status,
      detail: "The demo summary response did not match the expected shape.",
      code: "invalid_demo_summary",
    });
  }
  return summary;
}

export async function loadDemoOutbox(fetchImpl?: FetchLike): Promise<DemoOutboxMessage[]> {
  const response = await apiRequest(fetchImpl, "/api/demo/outbox", { method: "GET" });
  if (!response.ok) throw new ApiProblemError(await readProblem(response));
  const payload: unknown = await response.json();
  if (!Array.isArray(payload)) {
    throw new ApiProblemError({
      title: "Invalid demo outbox",
      status: response.status,
      detail: "The demo outbox response did not match the expected shape.",
      code: "invalid_demo_outbox",
    });
  }
  return payload.flatMap((item) => {
    const parsed = parseDemoOutboxMessage(item);
    return parsed ? [parsed] : [];
  });
}

export async function resetDemo(fetchImpl?: FetchLike): Promise<void> {
  const response = await apiRequest(fetchImpl, "/api/demo/reset", { method: "POST" });
  if (!response.ok) throw new ApiProblemError(await readProblem(response));
}
