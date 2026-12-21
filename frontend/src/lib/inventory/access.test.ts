import { describe, expect, it } from "vitest";
import { hasInventoryAccess, hasManagerAccess } from "./access";

describe("hasInventoryAccess", () => {
  it("allows Owner, Manager, and Inventory", () => {
    expect(hasInventoryAccess("Owner")).toBe(true);
    expect(hasInventoryAccess("Manager")).toBe(true);
    expect(hasInventoryAccess("Inventory")).toBe(true);
    expect(hasInventoryAccess("Cashier")).toBe(false);
  });
});

describe("hasManagerAccess", () => {
  it("allows Owner and Manager only", () => {
    expect(hasManagerAccess("Owner")).toBe(true);
    expect(hasManagerAccess("Manager")).toBe(true);
    expect(hasManagerAccess("Inventory")).toBe(false);
    expect(hasManagerAccess("Cashier")).toBe(false);
  });
});
