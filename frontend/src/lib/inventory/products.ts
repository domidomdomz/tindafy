import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isRecord,
  isText,
  nullableText,
  readJson,
} from "./parse";

export type ProductSummary = {
  id: string;
  name: string;
  sku: string;
  barcode: string | null;
  price: number;
  trackStock: boolean;
  trackExpiry: boolean;
  isActive: boolean;
};

export type ProductVariant = {
  id: string;
  name: string;
  sku: string;
  barcode: string | null;
  price: number;
  cost: number;
  isActive: boolean;
};

export type Product = {
  id: string;
  name: string;
  sku: string;
  barcode: string | null;
  price: number;
  cost: number;
  trackStock: boolean;
  trackExpiry: boolean;
  isTaxable: boolean;
  isActive: boolean;
  variants: ProductVariant[];
};

export type ProductWrite = {
  name: string;
  sku: string;
  barcode?: string | null;
  price: number;
  cost: number;
  trackStock?: boolean;
  trackExpiry?: boolean;
  isTaxable?: boolean;
  isActive?: boolean;
};

function parseVariant(value: unknown): ProductVariant | null {
  if (!isRecord(value)) return null;
  const barcode = nullableText(value.barcode);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    !isText(value.sku) ||
    barcode === undefined ||
    !isFiniteNumber(value.price) ||
    !isFiniteNumber(value.cost) ||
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
    cost: value.cost,
    isActive: value.isActive,
  };
}

export function parseProductSummary(value: unknown): ProductSummary | null {
  if (!isRecord(value)) return null;
  const barcode = nullableText(value.barcode);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    !isText(value.sku) ||
    barcode === undefined ||
    !isFiniteNumber(value.price) ||
    typeof value.trackStock !== "boolean" ||
    typeof value.trackExpiry !== "boolean" ||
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
    trackStock: value.trackStock,
    trackExpiry: value.trackExpiry,
    isActive: value.isActive,
  };
}

export function parseProductSummaries(value: unknown): ProductSummary[] | null {
  if (!Array.isArray(value)) return null;
  const items: ProductSummary[] = [];
  for (const item of value) {
    const parsed = parseProductSummary(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export function parseProduct(value: unknown): Product | null {
  if (!isRecord(value) || !Array.isArray(value.variants)) return null;
  const barcode = nullableText(value.barcode);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    !isText(value.sku) ||
    barcode === undefined ||
    !isFiniteNumber(value.price) ||
    !isFiniteNumber(value.cost) ||
    typeof value.trackStock !== "boolean" ||
    typeof value.trackExpiry !== "boolean" ||
    typeof value.isTaxable !== "boolean" ||
    typeof value.isActive !== "boolean"
  ) {
    return null;
  }

  const variants: ProductVariant[] = [];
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
    cost: value.cost,
    trackStock: value.trackStock,
    trackExpiry: value.trackExpiry,
    isTaxable: value.isTaxable,
    isActive: value.isActive,
    variants,
  };
}

export async function listProducts(q?: string, fetchImpl?: FetchLike): Promise<ProductSummary[]> {
  const path = q && q.trim().length > 0 ? `/api/products?q=${encodeURIComponent(q.trim())}` : "/api/products";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parseProductSummaries(await readJson(response));
  if (!items) throw invalidShape("Invalid products", "invalid_products", response.status);
  return items;
}

export async function getProduct(productId: string, fetchImpl?: FetchLike): Promise<Product> {
  const response = await apiRequest(fetchImpl, `/api/products/${productId}`, { method: "GET" });
  const product = parseProduct(await readJson(response));
  if (!product) throw invalidShape("Invalid product", "invalid_product", response.status);
  return product;
}

export async function createProduct(input: ProductWrite, fetchImpl?: FetchLike): Promise<Product> {
  const response = await apiRequest(fetchImpl, "/api/products", { method: "POST", body: input });
  const product = parseProduct(await readJson(response));
  if (!product) throw invalidShape("Invalid product", "invalid_product", response.status);
  return product;
}

export async function updateProduct(
  productId: string,
  input: ProductWrite,
  fetchImpl?: FetchLike,
): Promise<Product> {
  const response = await apiRequest(fetchImpl, `/api/products/${productId}`, {
    method: "PUT",
    body: input,
  });
  const product = parseProduct(await readJson(response));
  if (!product) throw invalidShape("Invalid product", "invalid_product", response.status);
  return product;
}
