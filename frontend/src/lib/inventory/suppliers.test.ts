import { describe, expect, it, vi } from "vitest";
import { deleteSupplier, parseSuppliers } from "./suppliers";

const supplier = {
  id: "sup1",
  name: "UniLab",
  phone: "09171234567",
  email: null,
  address: "Makati",
  notes: null,
  isActive: true,
};

function jsonResponse(status: number, body?: unknown) {
  if (body === undefined) return new Response(null, { status });
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseSuppliers", () => {
  it("parses supplier rows", () => {
    expect(parseSuppliers([supplier])).toEqual([supplier]);
  });
});

describe("deleteSupplier", () => {
  it("returns null on hard delete", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(204));
    await expect(deleteSupplier("sup1", fetchImpl)).resolves.toBeNull();
  });

  it("returns the deactivated supplier when referenced", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, { ...supplier, isActive: false }));
    await expect(deleteSupplier("sup1", fetchImpl)).resolves.toMatchObject({ isActive: false });
  });
});
