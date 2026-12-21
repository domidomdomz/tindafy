import { describe, expect, it } from "vitest";
import { hasPosAccess } from "./access";

describe("hasPosAccess", () => {
  it("allows Owner, Manager, and Cashier", () => {
    expect(hasPosAccess("Owner")).toBe(true);
    expect(hasPosAccess("Manager")).toBe(true);
    expect(hasPosAccess("Cashier")).toBe(true);
    expect(hasPosAccess("Inventory")).toBe(false);
  });
});
