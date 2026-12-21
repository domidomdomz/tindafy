import { describe, expect, it } from "vitest";
import {
  addCartLine,
  calculateCartTotals,
  cartLineKey,
  removeCartLine,
  setCartLineQuantity,
  type CartLine,
} from "./cart";
import { roundMoney } from "./money";
import { PAYMENT_METHODS, paymentsCoverTotal } from "./payments";

describe("roundMoney", () => {
  it("rounds away from zero to two places", () => {
    expect(roundMoney(10.004)).toBe(10);
    expect(roundMoney(10.005)).toBe(10.01);
    expect(roundMoney(10.015)).toBe(10.02);
    expect(roundMoney(-1.005)).toBe(-1.01);
  });
});

describe("cartLineKey", () => {
  it("joins product, variant, and lot", () => {
    expect(cartLineKey("p1", null, null)).toBe("p1::");
    expect(cartLineKey("p1", "v1", null)).toBe("p1:v1:");
    expect(cartLineKey("p1", "v1", "l1")).toBe("p1:v1:l1");
  });
});

describe("addCartLine / setCartLineQuantity / removeCartLine", () => {
  const base: Omit<CartLine, "key" | "quantity"> = {
    productId: "p1",
    productVariantId: null,
    lotId: null,
    name: "Biogesic",
    sku: "BIO-500",
    unitPrice: 8.5,
    isTaxable: true,
  };

  it("merges quantity when the same line is added again", () => {
    const once = addCartLine([], { ...base, quantity: 1 });
    const twice = addCartLine(once, { ...base, quantity: 2 });
    expect(twice).toHaveLength(1);
    expect(twice[0]?.quantity).toBe(3);
  });

  it("updates and removes lines by key", () => {
    const lines = addCartLine([], { ...base, quantity: 2 });
    const key = lines[0]!.key;
    expect(setCartLineQuantity(lines, key, 5)[0]?.quantity).toBe(5);
    expect(removeCartLine(lines, key)).toEqual([]);
  });

  it("drops the line when quantity is set to zero", () => {
    const lines = addCartLine([], { ...base, quantity: 2 });
    expect(setCartLineQuantity(lines, lines[0]!.key, 0)).toEqual([]);
  });
});

describe("calculateCartTotals", () => {
  it("multiplies qty by unit price and rounds away from zero", () => {
    const lines = addCartLine([], {
      productId: "p1",
      productVariantId: null,
      lotId: null,
      name: "Item",
      sku: "SKU",
      unitPrice: 10.005,
      isTaxable: false,
      quantity: 3,
    });
    const totals = calculateCartTotals(lines, 12);
    expect(totals.subtotal).toBe(30.02);
    expect(totals.taxTotal).toBe(0);
    expect(totals.grandTotal).toBe(30.02);
  });

  it("applies tax on taxable lines with away-from-zero rounding", () => {
    const lines = addCartLine([], {
      productId: "p1",
      productVariantId: null,
      lotId: null,
      name: "Item",
      sku: "SKU",
      unitPrice: 33.33,
      isTaxable: true,
      quantity: 2,
    });
    const totals = calculateCartTotals(lines, 12);
    expect(totals.subtotal).toBe(66.66);
    expect(totals.taxTotal).toBe(8);
    expect(totals.grandTotal).toBe(74.66);
  });

  it("sums mixed taxable and non-taxable lines", () => {
    let lines = addCartLine([], {
      productId: "p1",
      productVariantId: null,
      lotId: null,
      name: "A",
      sku: "A",
      unitPrice: 50,
      isTaxable: true,
      quantity: 2,
    });
    lines = addCartLine(lines, {
      productId: "p2",
      productVariantId: null,
      lotId: null,
      name: "B",
      sku: "B",
      unitPrice: 20,
      isTaxable: false,
      quantity: 1,
    });
    const totals = calculateCartTotals(lines, 12);
    expect(totals.subtotal).toBe(120);
    expect(totals.taxTotal).toBe(12);
    expect(totals.grandTotal).toBe(132);
  });

  it("returns zeros for an empty cart", () => {
    expect(calculateCartTotals([], 12)).toEqual({
      lines: [],
      subtotal: 0,
      taxTotal: 0,
      grandTotal: 0,
    });
  });
});

describe("paymentsCoverTotal", () => {
  it("requires known methods and an exact sum", () => {
    expect(PAYMENT_METHODS).toEqual(["Cash", "GCash", "Card", "BankTransfer", "Other"]);
    expect(paymentsCoverTotal([{ method: "Cash", amount: 100 }], 100)).toBe(true);
    expect(paymentsCoverTotal([{ method: "Cash", amount: 60 }, { method: "GCash", amount: 40 }], 100)).toBe(
      true,
    );
    expect(paymentsCoverTotal([{ method: "Cash", amount: 99 }], 100)).toBe(false);
    expect(paymentsCoverTotal([{ method: "Bitcoin", amount: 100 }], 100)).toBe(false);
  });
});
