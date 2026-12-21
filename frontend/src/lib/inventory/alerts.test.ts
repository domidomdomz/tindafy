import { describe, expect, it } from "vitest";
import { filterLowStock, isOpenPoStatus } from "./alerts";

describe("isOpenPoStatus", () => {
  it("treats Ordered and PartiallyReceived as open", () => {
    expect(isOpenPoStatus("Ordered")).toBe(true);
    expect(isOpenPoStatus("PartiallyReceived")).toBe(true);
    expect(isOpenPoStatus("Draft")).toBe(false);
    expect(isOpenPoStatus("Received")).toBe(false);
    expect(isOpenPoStatus("Cancelled")).toBe(false);
  });
});

describe("filterLowStock", () => {
  const products = [
    { id: "p1", name: "Biogesic", sku: "BIO-500", trackStock: true, isActive: true },
    { id: "p2", name: "Service", sku: "SVC", trackStock: false, isActive: true },
    { id: "p3", name: "Retired", sku: "OLD", trackStock: true, isActive: false },
  ];

  it("returns tracked active products at or below the threshold", () => {
    expect(
      filterLowStock(
        [
          { productId: "p1", productVariantId: null, quantityOnHand: 5 },
          { productId: "p2", productVariantId: null, quantityOnHand: 1 },
          { productId: "p3", productVariantId: null, quantityOnHand: 0 },
          { productId: "p1", productVariantId: "v1", quantityOnHand: 12 },
        ],
        products,
        5,
      ),
    ).toEqual([
      {
        productId: "p1",
        productVariantId: null,
        productName: "Biogesic",
        sku: "BIO-500",
        quantityOnHand: 5,
        threshold: 5,
      },
    ]);
  });

  it("sorts by on-hand then name", () => {
    const named = [
      { id: "a", name: "Zinc", sku: "Z", trackStock: true, isActive: true },
      { id: "b", name: "Aspirin", sku: "A", trackStock: true, isActive: true },
    ];
    expect(
      filterLowStock(
        [
          { productId: "a", productVariantId: null, quantityOnHand: 2 },
          { productId: "b", productVariantId: null, quantityOnHand: 2 },
        ],
        named,
        5,
      ).map((row) => row.productName),
    ).toEqual(["Aspirin", "Zinc"]);
  });
});
