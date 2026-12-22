import { describe, expect, it, vi } from "vitest";
import { loadBranches, loadOrgSettings, parseBranches, parseOrgSettings, saveOrgSettings } from "./client";

const settings = {
  name: "Mercado Uno",
  address: "123 Rizal St, Quezon City",
  taxId: "123-456-789-000",
  accentColorHex: "#1B6B43",
  currencyCode: "PHP",
  taxLabel: "VAT",
  taxPercent: 12,
  receiptHeader: "Salamat!",
  receiptFooter: "Balik kayo.",
  lowStockDefaultThreshold: 5,
  expiryWarnWithinDays: 30,
  loyaltyEnabled: true,
  loyaltyPointsPerCurrencyUnit: 1,
  loyaltyCurrencyPerPoint: 0.01,
  allowCashierSameDayVoid: false,
  isDemo: false,
};

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("parseOrgSettings", () => {
  it("accepts the organization settings contract", () => {
    expect(parseOrgSettings({ ...settings, address: null, taxId: null })).toEqual({
      ...settings,
      address: null,
      taxId: null,
    });
  });

  it("rejects a payload missing required fields", () => {
    expect(parseOrgSettings({ name: "Only a name" })).toBeNull();
    expect(parseOrgSettings({ ...settings, taxPercent: "12" })).toBeNull();
  });
});

describe("parseBranches", () => {
  it("parses a branch list", () => {
    expect(
      parseBranches([
        { id: "b1", name: "Main", code: "MAIN", isActive: true },
        { id: "b2", name: "Cubao", code: "CUBAO", isActive: false },
      ]),
    ).toEqual([
      { id: "b1", name: "Main", code: "MAIN", isActive: true },
      { id: "b2", name: "Cubao", code: "CUBAO", isActive: false },
    ]);
  });

  it("rejects a list containing an invalid branch", () => {
    expect(parseBranches([{ id: "b1", name: "Main" }])).toBeNull();
    expect(parseBranches({ id: "b1" })).toBeNull();
  });
});

describe("org requests", () => {
  it("loads settings with credentials", async () => {
    const fetchImpl = vi.fn(async () => jsonResponse(200, settings));
    await expect(loadOrgSettings(fetchImpl)).resolves.toEqual(settings);
    expect(fetchImpl).toHaveBeenCalledWith("/api/org/settings", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });

  it("saves a partial settings update", async () => {
    const fetchImpl = vi.fn(async () =>
      jsonResponse(200, { ...settings, accentColorHex: "#0E4D8A" }),
    );
    const update = { accentColorHex: "#0E4D8A", name: null };

    await expect(saveOrgSettings(update, fetchImpl)).resolves.toMatchObject({
      accentColorHex: "#0E4D8A",
    });
    expect(fetchImpl).toHaveBeenCalledWith("/api/org/settings", {
      method: "PUT",
      credentials: "include",
      headers: {
        Accept: "application/json",
        "Content-Type": "application/json",
      },
      body: JSON.stringify(update),
    });
  });

  it("loads branches", async () => {
    const branches = [{ id: "b1", name: "Main", code: "MAIN", isActive: true }];
    const fetchImpl = vi.fn(async () => jsonResponse(200, branches));
    await expect(loadBranches(fetchImpl)).resolves.toEqual(branches);
    expect(fetchImpl).toHaveBeenCalledWith("/api/org/branches", {
      method: "GET",
      credentials: "include",
      headers: { Accept: "application/json" },
    });
  });
});
