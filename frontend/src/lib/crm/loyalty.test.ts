import { describe, expect, it, vi } from "vitest";
import {
  earnLoyaltyPoints,
  getLoyaltyAccount,
  parseLoyaltyAccount,
  redeemLoyaltyPoints,
} from "./loyalty";

const account = {
  customerId: "c1",
  balance: 60,
  balanceCurrencyValue: 0.6,
  entries: [
    {
      id: "e1",
      entryType: "Redeem",
      points: 40,
      balanceAfter: 60,
      saleId: null,
      note: "Reward",
      createdAt: "2026-12-22T01:00:00Z",
    },
  ],
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseLoyaltyAccount", () => {
  it("accepts a loyalty account payload", () => {
    expect(parseLoyaltyAccount(account)).toEqual(account);
  });

  it("rejects invalid entries", () => {
    expect(parseLoyaltyAccount({ ...account, entries: [{ id: "x" }] })).toBeNull();
  });
});

describe("loyalty requests", () => {
  it("loads an account", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, account));
    await expect(getLoyaltyAccount("c1", fetchImpl)).resolves.toEqual(account);
    expect(fetchImpl).toHaveBeenCalledWith("/api/customers/c1/loyalty", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });

  it("earns and redeems points", async () => {
    const earnFetch = vi.fn(async () => jsonResponse(200, { ...account, balance: 100 }));
    await expect(earnLoyaltyPoints("c1", 10, "Promo", earnFetch)).resolves.toMatchObject({
      balance: 100,
    });
    expect(earnFetch).toHaveBeenCalledWith("/api/customers/c1/loyalty/earn", {
      method: "POST",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ points: 10, note: "Promo" }),
    });

    const redeemFetch = vi.fn(async () => jsonResponse(200, account));
    await expect(redeemLoyaltyPoints("c1", 40, null, redeemFetch)).resolves.toEqual(account);
  });
});
