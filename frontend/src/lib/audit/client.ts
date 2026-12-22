import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isRecord,
  isText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export type AuditEntry = {
  id: string;
  actorUserId: string;
  action: string;
  entityType: string;
  entityId: string;
  details: string | null;
  createdAt: string;
};

export type AuditList = {
  items: AuditEntry[];
};

function isGuid(value: unknown): value is string {
  return (
    typeof value === "string" &&
    /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value)
  );
}

export function parseAuditEntry(value: unknown): AuditEntry | null {
  if (!isRecord(value)) return null;
  if (
    !isGuid(value.id) ||
    !isGuid(value.actorUserId) ||
    !isText(value.action) ||
    !isText(value.entityType) ||
    !isGuid(value.entityId)
  ) {
    return null;
  }
  const createdAt = parseInstant(value.createdAt);
  if (!createdAt) return null;
  if (value.details != null && !isText(value.details)) return null;
  return {
    id: value.id,
    actorUserId: value.actorUserId,
    action: value.action,
    entityType: value.entityType,
    entityId: value.entityId,
    details: value.details ?? null,
    createdAt,
  };
}

export function parseAuditList(value: unknown): AuditList | null {
  if (!isRecord(value) || !Array.isArray(value.items)) return null;
  const items: AuditEntry[] = [];
  for (const row of value.items) {
    const parsed = parseAuditEntry(row);
    if (!parsed) return null;
    items.push(parsed);
  }
  return { items };
}

export async function getAuditLog(
  options?: { take?: number; before?: string },
  fetchImpl?: FetchLike,
): Promise<AuditList> {
  const params = new URLSearchParams();
  if (options?.take != null) params.set("take", String(options.take));
  if (options?.before) params.set("before", options.before);
  const query = params.toString();
  const path = query ? `/api/audit?${query}` : "/api/audit";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const parsed = parseAuditList(await readJson(response));
  if (!parsed) throw invalidShape("Invalid audit log", "invalid_audit_log", response.status);
  return parsed;
}
