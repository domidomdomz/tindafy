import { apiRequest, type FetchLike } from "@/lib/api/http";
import {
  invalidShape,
  isFiniteNumber,
  isRecord,
  isText,
  nullableText,
  parseInstant,
  readJson,
} from "@/lib/inventory/parse";

export type Customer = {
  id: string;
  name: string;
  phone: string | null;
  notes: string | null;
  isActive: boolean;
};

export type CustomerWrite = {
  name: string;
  phone?: string | null;
  notes?: string | null;
  isActive?: boolean;
};

export type CustomerSaleSummary = {
  id: string;
  branchId: string;
  status: string;
  grandTotal: number;
  completedAt: string;
};

export function parseCustomer(value: unknown): Customer | null {
  if (!isRecord(value)) return null;
  const phone = nullableText(value.phone);
  const notes = nullableText(value.notes);
  if (
    !isText(value.id) ||
    !isText(value.name) ||
    phone === undefined ||
    notes === undefined ||
    typeof value.isActive !== "boolean"
  ) {
    return null;
  }
  return {
    id: value.id,
    name: value.name,
    phone,
    notes,
    isActive: value.isActive,
  };
}

export function parseCustomers(value: unknown): Customer[] | null {
  if (!Array.isArray(value)) return null;
  const items: Customer[] = [];
  for (const item of value) {
    const parsed = parseCustomer(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export function parseCustomerSaleSummary(value: unknown): CustomerSaleSummary | null {
  if (!isRecord(value)) return null;
  const completedAt = parseInstant(value.completedAt);
  if (
    !isText(value.id) ||
    !isText(value.branchId) ||
    !isText(value.status) ||
    !isFiniteNumber(value.grandTotal) ||
    !completedAt
  ) {
    return null;
  }
  return {
    id: value.id,
    branchId: value.branchId,
    status: value.status,
    grandTotal: value.grandTotal,
    completedAt,
  };
}

export function parseCustomerSales(value: unknown): CustomerSaleSummary[] | null {
  if (!Array.isArray(value)) return null;
  const items: CustomerSaleSummary[] = [];
  for (const item of value) {
    const parsed = parseCustomerSaleSummary(item);
    if (!parsed) return null;
    items.push(parsed);
  }
  return items;
}

export async function listCustomers(q?: string, fetchImpl?: FetchLike): Promise<Customer[]> {
  const path =
    q && q.trim().length > 0 ? `/api/customers?q=${encodeURIComponent(q.trim())}` : "/api/customers";
  const response = await apiRequest(fetchImpl, path, { method: "GET" });
  const items = parseCustomers(await readJson(response));
  if (!items) throw invalidShape("Invalid customers", "invalid_customers", response.status);
  return items;
}

export async function getCustomer(customerId: string, fetchImpl?: FetchLike): Promise<Customer> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}`, { method: "GET" });
  const customer = parseCustomer(await readJson(response));
  if (!customer) throw invalidShape("Invalid customer", "invalid_customer", response.status);
  return customer;
}

export async function listCustomerSales(
  customerId: string,
  fetchImpl?: FetchLike,
): Promise<CustomerSaleSummary[]> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}/sales`, {
    method: "GET",
  });
  const items = parseCustomerSales(await readJson(response));
  if (!items) throw invalidShape("Invalid customer sales", "invalid_customer_sales", response.status);
  return items;
}

export async function createCustomer(input: CustomerWrite, fetchImpl?: FetchLike): Promise<Customer> {
  const response = await apiRequest(fetchImpl, "/api/customers", { method: "POST", body: input });
  const customer = parseCustomer(await readJson(response));
  if (!customer) throw invalidShape("Invalid customer", "invalid_customer", response.status);
  return customer;
}

export async function updateCustomer(
  customerId: string,
  input: CustomerWrite,
  fetchImpl?: FetchLike,
): Promise<Customer> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}`, {
    method: "PUT",
    body: input,
  });
  const customer = parseCustomer(await readJson(response));
  if (!customer) throw invalidShape("Invalid customer", "invalid_customer", response.status);
  return customer;
}

export async function deleteCustomer(
  customerId: string,
  fetchImpl?: FetchLike,
): Promise<Customer | null> {
  const response = await apiRequest(fetchImpl, `/api/customers/${customerId}`, { method: "DELETE" });
  if (response.status === 204) return null;
  const customer = parseCustomer(await readJson(response));
  if (!customer) throw invalidShape("Invalid customer", "invalid_customer", response.status);
  return customer;
}
