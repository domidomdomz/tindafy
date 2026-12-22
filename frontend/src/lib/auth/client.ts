import { apiRequest, isRecord, type FetchLike } from "@/lib/api/http";
import { ApiProblemError, readProblem, type ProblemDetails } from "@/lib/api/problem";

export type { FetchLike };

export type AuthSession = {
  userId: string;
  organizationId: string;
  email: string;
  role: string;
  isDemo: boolean;
  branchId: string | null;
};

function isId(value: unknown): value is string {
  return typeof value === "string" && value.length > 0;
}

export function parseAuthSession(value: unknown): AuthSession | null {
  if (!isRecord(value)) return null;
  if (!isId(value.userId) || !isId(value.organizationId) || !isId(value.email) || !isId(value.role)) {
    return null;
  }
  if (typeof value.isDemo !== "boolean") return null;
  if (!(value.branchId === null || isId(value.branchId))) return null;

  return {
    userId: value.userId,
    organizationId: value.organizationId,
    email: value.email,
    role: value.role,
    isDemo: value.isDemo,
    branchId: value.branchId,
  };
}

function invalidSession(status: number): ApiProblemError {
  return new ApiProblemError({
    title: "Invalid session",
    status,
    detail: "The session response did not match the expected shape.",
    code: "invalid_session",
  });
}

async function readSession(response: Response): Promise<AuthSession> {
  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response));
  }

  let payload: unknown;
  try {
    payload = await response.json();
  } catch {
    throw invalidSession(response.status);
  }

  const session = parseAuthSession(payload);
  if (!session) throw invalidSession(response.status);
  return session;
}

export async function loadSession(fetchImpl?: FetchLike): Promise<AuthSession | null> {
  const response = await apiRequest(fetchImpl, "/api/auth/me", { method: "GET" });
  if (response.status === 401) return null;
  return readSession(response);
}

export async function refreshSession(fetchImpl?: FetchLike): Promise<AuthSession | null> {
  const response = await apiRequest(fetchImpl, "/api/auth/refresh", { method: "POST" });
  if (response.status === 401) return null;
  return readSession(response);
}

export async function login(
  input: { email: string; password: string },
  fetchImpl?: FetchLike,
): Promise<AuthSession> {
  const response = await apiRequest(fetchImpl, "/api/auth/login", {
    method: "POST",
    body: input,
  });
  return readSession(response);
}

export async function demoLogin(
  role: "Owner" | "Manager" | "Cashier" | "Inventory",
  fetchImpl?: FetchLike,
): Promise<AuthSession> {
  const response = await apiRequest(fetchImpl, "/api/auth/demo-login", {
    method: "POST",
    body: { role },
  });
  return readSession(response);
}

export async function registerOrg(
  input: { organizationName: string; email: string; password: string },
  fetchImpl?: FetchLike,
): Promise<AuthSession> {
  const response = await apiRequest(fetchImpl, "/api/auth/register-org", {
    method: "POST",
    body: input,
  });
  return readSession(response);
}

export async function logout(fetchImpl?: FetchLike): Promise<void> {
  const response = await apiRequest(fetchImpl, "/api/auth/logout", { method: "POST" });
  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response));
  }
}

export async function selectBranch(
  branchId: string,
  fetchImpl?: FetchLike,
): Promise<AuthSession> {
  const response = await apiRequest(fetchImpl, "/api/auth/select-branch", {
    method: "POST",
    body: { branchId },
  });
  return readSession(response);
}

export function fieldError(problem: ProblemDetails | null, field: string): string | undefined {
  if (!problem?.errors) return undefined;
  const key = field.length === 0 ? field : field.charAt(0).toLowerCase() + field.slice(1);
  return problem.errors[key]?.[0] ?? problem.errors[field]?.[0];
}
