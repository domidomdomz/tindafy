import { describe, expect, it, vi } from "vitest";
import { deleteCustomer, parseCustomers, parseCustomerSales } from "./customers";

const customer = {
  id: "c1",
  name: "Ana Reyes",
  phone: "09171234567",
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

describe("parseCustomers", () => {
  it("parses customer rows", () => {
    expect(parseCustomers([customer])).toEqual([customer]);
  });
});

describe("parseCustomerSales", () => {
  it("parses sale history rows", () => {
    expect(
      parseCustomerSales([
        {
          id: "s1",
          branchId: "b1",
          status: "Completed",
          grandTotal: 112,
          completedAt: "2026-12-22T01:00:00Z",
        },
      ]),
    ).toEqual([
      {
        id: "s1",
        branchId: "b1",
        status: "Completed",
        grandTotal: 112,
        completedAt: "2026-12-22T01:00:00Z",
      },
    ]);
  });
});

describe("deleteCustomer", () => {
  it("returns null on hard delete", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(204));
    await expect(deleteCustomer("c1", fetchImpl)).resolves.toBeNull();
  });

  it("returns the deactivated customer when referenced", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, { ...customer, isActive: false }));
    await expect(deleteCustomer("c1", fetchImpl)).resolves.toMatchObject({ isActive: false });
  });
});
