import { apiRequest, type FetchLike } from "@/lib/api/http";
import { invalidShape, isRecord, isText, nullableText, readJson } from "./parse";

export type Supplier = {
  id: string;
  name: string;
  phone: string | null;
  email: string | null;
  address: string | null;
  notes: string | null;
  isActive: boolean;
};

export type SupplierWrite = {
  name: string;
  phone?: string | null;
  email?: string | null;
  address?: string | null;
  notes?: string | null;
  isActive?: boolean;
};

export function parseSupplier(value: unknown): Supplier | null {
  if (!isRecord(value)) return null;
  const phone = nullableText(value.phone);
  const email = nullableText(value.email);
  const address = nullableText(value.address);
  const notes = nullableText(value.notes);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    phone === undefined ||
    email === undefined ||
    address === undefined ||
    notes === undefined ||
    typeof value.isActive !== "boolean"
  ) {
    return null;
  }
  return {
    id: value.id,
    name: value.name,
    phone,
    email,
    address,
    notes,
    isActive: value.isActive,
  };
}

export function parseSuppliers(value: unknown): Supplier[] | null {
  if (!Array.isArray(value)) return null;
  const items: Supplier[] = [];
  for (const item of value) {
    const parsed = parseSupplier(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export async function listSuppliers(q?: string, fetchImpl?: FetchLike): Promise<Supplier[]> {
  const path =
    q && q.trim().length > 0 ? `/api/suppliers?q=${encodeURIComponent(q.trim())}` : "/api/suppliers";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parseSuppliers(await readJson(response));
  if (!items) throw invalidShape("Invalid suppliers", "invalid_suppliers", response.status);
  return items;
}

export async function getSupplier(supplierId: string, fetchImpl?: FetchLike): Promise<Supplier> {
  const response = await apiRequest(fetchImpl, `/api/suppliers/${supplierId}`, { method: "GET" });
  const supplier = parseSupplier(await readJson(response));
  if (!supplier) throw invalidShape("Invalid supplier", "invalid_supplier", response.status);
  return supplier;
}

export async function createSupplier(input: SupplierWrite, fetchImpl?: FetchLike): Promise<Supplier> {
  const response = await apiRequest(fetchImpl, "/api/suppliers", { method: "POST", body: input });
  const supplier = parseSupplier(await readJson(response));
  if (!supplier) throw invalidShape("Invalid supplier", "invalid_supplier", response.status);
  return supplier;
}

export async function updateSupplier(
  supplierId: string,
  input: SupplierWrite,
  fetchImpl?: FetchLike,
): Promise<Supplier> {
  const response = await apiRequest(fetchImpl, `/api/suppliers/${supplierId}`, {
    method: "PUT",
    body: input,
  });
  const supplier = parseSupplier(await readJson(response));
  if (!supplier) throw invalidShape("Invalid supplier", "invalid_supplier", response.status);
  return supplier;
}

export async function deleteSupplier(
  supplierId: string,
  fetchImpl?: FetchLike,
): Promise<Supplier | null> {
  const response = await apiRequest(fetchImpl, `/api/suppliers/${supplierId}`, { method: "DELETE" });
  if (response.status === 204) return null;
  const supplier = parseSupplier(await readJson(response));
  if (!supplier) throw invalidShape("Invalid supplier", "invalid_supplier", response.status);
  return supplier;
}
