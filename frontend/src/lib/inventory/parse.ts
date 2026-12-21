import { isRecord } from "@/lib/api/http";
import { ApiProblemError, readProblem } from "@/lib/api/problem";

export function isText(value: unknown): value is string {
  return typeof value === "string" && value.length > 0;
}

export function nullableText(value: unknown): string | null | undefined {
  if (value === null) return null;
  if (typeof value === "string") return value;
  return undefined;
}

export function isFiniteNumber(value: unknown): value is number {
  return typeof value === "number" && Number.isFinite(value);
}

export function isGuidOrNull(value: unknown): value is string | null {
  return value === null || isText(value);
}

export async function readJson(response: Response): Promise<unknown> {
  if (!response.ok) {
    throw new ApiProblemError(await readProblem(response));
  }
  if (response.status === 204) return null;
  return response.json() as Promise<unknown>;
}

export function invalidShape(title: string, code: string, status: number): ApiProblemError {
  return new ApiProblemError({
    title,
    status,
    detail: `${title} did not match the expected shape.`,
    code,
  });
}

export function parseDateOnly(value: unknown): string | null | undefined {
  if (value === null) return null;
  if (typeof value === "string" && /^\d{4}-\d{2}-\d{2}/.test(value)) {
    return value.slice(0, 10);
  }
  return undefined;
}

export function parseInstant(value: unknown): string | null | undefined {
  if (value === null) return null;
  if (typeof value === "string" && value.length > 0) return value;
  return undefined;
}

export { isRecord };
