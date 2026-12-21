export const OPEN_PO_STATUSES = ["Ordered", "PartiallyReceived"] as const;

export type OpenPoStatus = (typeof OPEN_PO_STATUSES)[number];

export function isOpenPoStatus(status: string): status is OpenPoStatus {
  return OPEN_PO_STATUSES.includes(status as OpenPoStatus);
}

export type StockQtyRow = {
  productId: string;
  productVariantId: string | null;
  quantityOnHand: number;
};

export type ProductStockMeta = {
  id: string;
  name: string;
  sku: string;
  trackStock: boolean;
  isActive: boolean;
};

export type LowStockAlert = {
  productId: string;
  productVariantId: string | null;
  productName: string;
  sku: string;
  quantityOnHand: number;
  threshold: number;
};

export function filterLowStock(
  stock: StockQtyRow[],
  products: ProductStockMeta[],
  threshold: number,
): LowStockAlert[] {
  const byId = new Map(products.map((product) => [product.id, product]));
  const alerts: LowStockAlert[] = [];

  for (const row of stock) {
    const product = byId.get(row.productId);
    if (!product || !product.trackStock || !product.isActive) continue;
    if (row.quantityOnHand > threshold) continue;
    alerts.push({
      productId: row.productId,
      productVariantId: row.productVariantId,
      productName: product.name,
      sku: product.sku,
      quantityOnHand: row.quantityOnHand,
      threshold,
    });
  }

  return alerts.sort((a, b) => a.quantityOnHand - b.quantityOnHand || a.productName.localeCompare(b.productName));
}
