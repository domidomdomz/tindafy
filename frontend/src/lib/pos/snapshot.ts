import { apiRequest, type FetchLike } from "@/lib/api/http";
import type { Product, ProductSummary } from "@/lib/inventory/products";
import {
  invalidShape,
  isFiniteNumber,
  isRecord,
  isText,
  nullableText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";
import { POS_SNAPSHOTS_STORE, withOfflineStore } from "./offline-db";

export type PosSnapshotVariant = {
  id: string;
  name: string;
  sku: string;
  barcode: string | null;
  price: number;
  isActive: boolean;
};

export type PosSnapshotProduct = {
  id: string;
  name: string;
  sku: string;
  barcode: string | null;
  price: number;
  trackStock: boolean;
  trackExpiry: boolean;
  isTaxable: boolean;
  isActive: boolean;
  variants: PosSnapshotVariant[];
};

export type PosSnapshotStock = {
  productId: string;
  productVariantId: string | null;
  quantityOnHand: number;
};

export type PosSnapshotLot = {
  id: string;
  productId: string;
  productVariantId: string | null;
  lotCode: string;
  expiryDate: string;
  quantity: number;
};

export type PosSnapshot = {
  branchId: string;
  snapshotAt: string;
  snapshotVersion: string;
  products: PosSnapshotProduct[];
  stock: PosSnapshotStock[];
  lots: PosSnapshotLot[];
};

export type SnapshotCache = {
  put(snapshot: PosSnapshot): Promise<void>;
  get(branchId: string): Promise<PosSnapshot | null>;
};

function parseVariant(value: unknown): PosSnapshotVariant | null {
  if (!isRecord(value)) return null;
  const barcode = nullableText(value.barcode);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    !isText(value.sku) ||
    barcode === undefined ||
    !isFiniteNumber(value.price) ||
    typeof value.isActive !== "boolean"
  ) {
    return null;
  }
  return {
    id: value.id,
    name: value.name,
    sku: value.sku,
    barcode,
    price: value.price,
    isActive: value.isActive,
  };
}

function parseProduct(value: unknown): PosSnapshotProduct | null {
  if (!isRecord(value) || !Array.isArray(value.variants)) return null;
  const barcode = nullableText(value.barcode);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    !isText(value.sku) ||
    barcode === undefined ||
    !isFiniteNumber(value.price) ||
    typeof value.trackStock !== "boolean" ||
    typeof value.trackExpiry !== "boolean" ||
    typeof value.isTaxable !== "boolean" ||
    typeof value.isActive !== "boolean"
  ) {
    return null;
  }
  const variants: PosSnapshotVariant[] = [];
  for (const item of value.variants) {
    const variant = parseVariant(item);
    if (!variant) return null;
    variants.push(variant);
  }
  return {
    id: value.id,
    name: value.name,
    sku: value.sku,
    barcode,
    price: value.price,
    trackStock: value.trackStock,
    trackExpiry: value.trackExpiry,
    isTaxable: value.isTaxable,
    isActive: value.isActive,
    variants,
  };
}

function parseStock(value: unknown): PosSnapshotStock | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.productId) ||
    !(value.productVariantId === null || isText(value.productVariantId)) ||
    !isFiniteNumber(value.quantityOnHand)
  ) {
    return null;
  }
  return {
    productId: value.productId,
    productVariantId: value.productVariantId,
    quantityOnHand: value.quantityOnHand,
  };
}

function parseLot(value: unknown): PosSnapshotLot | null {
  if (!isRecord(value)) return null;
  if (
    !isText(value.id) ||
    !isText(value.productId) ||
    !(value.productVariantId === null || isText(value.productVariantId)) ||
    !isText(value.lotCode) ||
    typeof value.expiryDate !== "string" ||
    !isFiniteNumber(value.quantity)
  ) {
    return null;
  }
  return {
    id: value.id,
    productId: value.productId,
    productVariantId: value.productVariantId,
    lotCode: value.lotCode,
    expiryDate: value.expiryDate.slice(0, 10),
    quantity: value.quantity,
  };
}

export function parsePosSnapshot(value: unknown): PosSnapshot | null {
  if (
    !isRecord(value) ||
    !Array.isArray(value.products) ||
    !Array.isArray(value.stock) ||
    !Array.isArray(value.lots)
  ) {
    return null;
  }
  const snapshotAt = parseInstant(value.snapshotAt);
  if (!isText(value.branchId) || !snapshotAt || !isText(value.snapshotVersion)) {
    return null;
  }

  const products: PosSnapshotProduct[] = [];
  for (const item of value.products) {
    const product = parseProduct(item);
    if (!product) return null;
    products.push(product);
  }

  const stock: PosSnapshotStock[] = [];
  for (const item of value.stock) {
    const row = parseStock(item);
    if (!row) return null;
    stock.push(row);
  }

  const lots: PosSnapshotLot[] = [];
  for (const item of value.lots) {
    const lot = parseLot(item);
    if (!lot) return null;
    lots.push(lot);
  }

  return {
    branchId: value.branchId,
    snapshotAt,
    snapshotVersion: value.snapshotVersion,
    products,
    stock,
    lots,
  };
}

export function productSummariesFromSnapshot(snapshot: PosSnapshot): ProductSummary[] {
  return snapshot.products
    .filter((product) => product.isActive)
    .map((product) => ({
      id: product.id,
      name: product.name,
      sku: product.sku,
      barcode: product.barcode,
      price: product.price,
      trackStock: product.trackStock,
      trackExpiry: product.trackExpiry,
      isActive: product.isActive,
    }));
}

export function productFromSnapshot(
  snapshot: PosSnapshot,
  productId: string,
): Product | null {
  const product = snapshot.products.find((row) => row.id === productId);
  if (!product) return null;
  return {
    id: product.id,
    name: product.name,
    sku: product.sku,
    barcode: product.barcode,
    price: product.price,
    cost: 0,
    trackStock: product.trackStock,
    trackExpiry: product.trackExpiry,
    isTaxable: product.isTaxable,
    isActive: product.isActive,
    variants: product.variants.map((variant) => ({
      id: variant.id,
      name: variant.name,
      sku: variant.sku,
      barcode: variant.barcode,
      price: variant.price,
      cost: 0,
      isActive: variant.isActive,
    })),
  };
}

export async function fetchPosSnapshot(fetchImpl?: FetchLike): Promise<PosSnapshot> {
  const response = await apiRequest(fetchImpl, "/api/pos/snapshot", { method: "GET" });
  const parsed = parsePosSnapshot(await readJson(response));
  if (!parsed) throw invalidShape("Invalid POS snapshot", "invalid_pos_snapshot", response.status);
  return parsed;
}

export function createMemorySnapshotCache(
  seed: readonly PosSnapshot[] = [],
): SnapshotCache {
  const map = new Map<string, PosSnapshot>(seed.map((row) => [row.branchId, row]));
  return {
    async put(snapshot) {
      map.set(snapshot.branchId, snapshot);
    },
    async get(branchId) {
      return map.get(branchId) ?? null;
    },
  };
}

export function createIndexedDbSnapshotCache(
  indexedDBImpl: IDBFactory = globalThis.indexedDB,
): SnapshotCache {
  return {
    async put(snapshot) {
      await withOfflineStore(indexedDBImpl, POS_SNAPSHOTS_STORE, "readwrite", (store) =>
        store.put(snapshot),
      );
    },
    async get(branchId) {
      const value = await withOfflineStore(
        indexedDBImpl,
        POS_SNAPSHOTS_STORE,
        "readonly",
        (store) => store.get(branchId),
      );
      return (value as PosSnapshot | undefined) ?? null;
    },
  };
}
