import { describe, expect, it, vi } from "vitest";
import { hasAuditAccess } from "./access";
import { getAuditLog, parseAuditEntry, parseAuditList } from "./client";

const entry = {
  id: "11111111-1111-1111-1111-111111111111",
  actorUserId: "22222222-2222-2222-2222-222222222222",
  action: "sale.void",
  entityType: "Sale",
  entityId: "33333333-3333-3333-3333-333333333333",
  details: "Branch x",
  createdAt: "2026-12-22T10:00:00Z",
};

function jsonResponse(status: number, body?: unknown) {
  if (body === undefined) return new Response(null, { status });
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("hasAuditAccess", () => {
  it("allows Owner only", () => {
    expect(hasAuditAccess("Owner")).toBe(true);
    expect(hasAuditAccess("Manager")).toBe(false);
    expect(hasAuditAccess("Cashier")).toBe(false);
    expect(hasAuditAccess("Inventory")).toBe(false);
  });
});

describe("parseAuditList", () => {
  it("parses entries", () => {
    expect(parseAuditList({ items: [entry] })).toEqual({ items: [entry] });
  });

  it("rejects invalid shapes", () => {
    expect(parseAuditEntry({ ...entry, action: 1 })).toBeNull();
    expect(parseAuditList({ items: [{ ...entry, id: "bad" }] })).toBeNull();
  });
});

describe("getAuditLog", () => {
  it("fetches with take and before", async () => {
    const fetchImpl = vi.fn().mockResolvedValue(jsonResponse(200, { items: [entry] }));
    const result = await getAuditLog(
      { take: 25, before: "2026-12-22T10:00:00.0000000+00:00" },
      fetchImpl,
    );
    expect(result.items).toHaveLength(1);
    expect(fetchImpl.mock.calls[0][0]).toContain("/api/audit?");
    expect(fetchImpl.mock.calls[0][0]).toContain("take=25");
    expect(fetchImpl.mock.calls[0][0]).toContain("before=");
  });
});
