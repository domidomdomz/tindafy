import { apiRequest, isRecord, type FetchLike } from "@/lib/api/http";
import { ApiProblemError, readProblem } from "@/lib/api/problem";

export type OrgSettings = {
  name: string;
  address: string | null;
  taxId: string | null;
  accentColorHex: string;
  currencyCode: string;
  taxLabel: string;
  taxPercent: number;
  receiptHeader: string | null;
  receiptFooter: string | null;
  lowStockDefaultThreshold: number;
  expiryWarnWithinDays: number;
  loyaltyEnabled: boolean;
  loyaltyPointsPerCurrencyUnit: number;
  loyaltyCurrencyPerPoint: number;
  allowCashierSameDayVoid: boolean;
  isDemo: boolean;
};

export type OrgSettingsUpdate = {
  name?: string | null;
  address?: string | null;
  taxId?: string | null;
  accentColorHex?: string | null;
  currencyCode?: string | null;
  taxLabel?: string | null;
  taxPercent?: number | null;
  receiptHeader?: string | null;
  receiptFooter?: string | null;
  lowStockDefaultThreshold?: number | null;
  expiryWarnWithinDays?: number | null;
  loyaltyEnabled?: boolean | null;
  loyaltyPointsPerCurrencyUnit?: number | null;
  loyaltyCurrencyPerPoint?: number | null;
  allowCashierSameDayVoid?: boolean | null;
};

export type Branch = {
  id: string;
  name: string;
  code: string;
  isActive: boolean;
};

function isText(value: unknown): value is string {
  return typeof value === "string" && value.length > 0;
}

function nullableText(value: unknown): string | null | undefined {
  if (value === null) return null;
  if (typeof value === "string") return value;
  return undefined;
}

export function parseOrgSettings(value: unknown): OrgSettings | null {
  if (!isRecord(value)) return null;

  const address = nullableText(value.address);
  const taxId = nullableText(value.taxId);
  const receiptHeader = nullableText(value.receiptHeader);
  const receiptFooter = nullableText(value.receiptFooter);

  if (
    !isText(value.name) ||
    address === undefined ||
    taxId === undefined ||
    !isText(value.accentColorHex) ||
    !isText(value.currencyCode) ||
    !isText(value.taxLabel) ||
    typeof value.taxPercent !== "number" ||
    !Number.isFinite(value.taxPercent) ||
    receiptHeader === undefined ||
    receiptFooter === undefined ||
    typeof value.lowStockDefaultThreshold !== "number" ||
    !Number.isInteger(value.lowStockDefaultThreshold) ||
    typeof value.expiryWarnWithinDays !== "number" ||
    !Number.isInteger(value.expiryWarnWithinDays) ||
    typeof value.loyaltyEnabled !== "boolean" ||
    typeof value.loyaltyPointsPerCurrencyUnit !== "number" ||
    !Number.isFinite(value.loyaltyPointsPerCurrencyUnit) ||
    typeof value.loyaltyCurrencyPerPoint !== "number" ||
    !Number.isFinite(value.loyaltyCurrencyPerPoint) ||
    typeof value.allowCashierSameDayVoid !== "boolean" ||
    typeof value.isDemo !== "boolean"
  ) {
    return null;
  }

  return {
    name: value.name,
    address,
    taxId,
    accentColorHex: value.accentColorHex,
    currencyCode: value.currencyCode,
    taxLabel: value.taxLabel,
    taxPercent: value.taxPercent,
    receiptHeader,
    receiptFooter,
    lowStockDefaultThreshold: value.lowStockDefaultThreshold,
    expiryWarnWithinDays: value.expiryWarnWithinDays,
    loyaltyEnabled: value.loyaltyEnabled,
    loyaltyPointsPerCurrencyUnit: value.loyaltyPointsPerCurrencyUnit,
    loyaltyCurrencyPerPoint: value.loyaltyCurrencyPerPoint,
    allowCashierSameDayVoid: value.allowCashierSameDayVoid,
    isDemo: value.isDemo,
  };
}

function parseBranch(value: unknown): Branch | null {
  if (!isRecord(value)) return null;
  if (!isText(value.id) || !isText(value.name) || !isText(value.code)) return null;
  if (typeof value.isActive !== "boolean") return null;
  return { id: value.id, name: value.name, code: value.code, isActive: value.isActive };
}

export function parseBranches(value: unknown): Branch[] | null {
  if (!Array.isArray(value)) return null;
  const branches: Branch[] = [];
  for (const item of value) {
    const branch = parseBranch(item);
    if (!branch) return null;
    branches.push(branch);
  }
  return branches;
}

async function readJson(response: Response): Promise<unknown> {
  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response));
  }
  return response.json() as Promise<unknown>;
}

export async function loadOrgSettings(fetchImpl?: FetchLike): Promise<OrgSettings> {
  const response = await apiRequest(fetchImpl, "/api/org/settings", { method: "GET" });
  const settings = parseOrgSettings(await readJson(response));
  if (!settings) {
    throw new ApiProblemError({
      title: "Invalid settings",
      status: response.status,
      detail: "Organization settings did not match the expected shape.",
      code: "invalid_org_settings",
    });
  }
  return settings;
}

export async function saveOrgSettings(
  update: OrgSettingsUpdate,
  fetchImpl?: FetchLike,
): Promise<OrgSettings> {
  const response = await apiRequest(fetchImpl, "/api/org/settings", {
    method: "PUT",
    body: update,
  });
  const settings = parseOrgSettings(await readJson(response));
  if (!settings) {
    throw new ApiProblemError({
      title: "Invalid settings",
      status: response.status,
      detail: "Organization settings did not match the expected shape.",
      code: "invalid_org_settings",
    });
  }
  return settings;
}

export async function loadBranches(fetchImpl?: FetchLike): Promise<Branch[]> {
  const response = await apiRequest(fetchImpl, "/api/org/branches", { method: "GET" });
  const branches = parseBranches(await readJson(response));
  if (!branches) {
    throw new ApiProblemError({
      title: "Invalid branches",
      status: response.status,
      detail: "The branch list did not match the expected shape.",
      code: "invalid_branches",
    });
  }
  return branches;
}
