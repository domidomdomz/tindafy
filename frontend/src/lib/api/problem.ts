import { isRecord } from "./http";

export type ProblemDetails = {
  type?: string;
  title: string;
  status: number;
  detail?: string;
  instance?: string;
  code?: string;
  errors?: Record<string, string[]>;
};

const fallbackTitle = "Request failed";

export class ApiProblemError extends Error {
  readonly problem: ProblemDetails;

  constructor(problem: ProblemDetails) {
    super(problem.detail ?? problem.title);
    this.name = "ApiProblemError";
    this.problem = problem;
  }
}

function camelCaseKey(key: string): string {
  if (key.length === 0) return key;
  return key.charAt(0).toLowerCase() + key.slice(1);
}

function normalizeErrors(value: unknown): Record<string, string[]> | undefined {
  if (!isRecord(value)) return undefined;

  const errors: Record<string, string[]> = {};
  for (const [key, messages] of Object.entries(value)) {
    if (!Array.isArray(messages)) continue;
    const text = messages.filter(
      (message): message is string => typeof message === "string" && message.length > 0,
    );
    if (text.length === 0) continue;
    errors[camelCaseKey(key)] = text;
  }

  return Object.keys(errors).length > 0 ? errors : undefined;
}

export function parseProblemDetails(payload: unknown, fallbackStatus = 0): ProblemDetails {
  if (!isRecord(payload)) {
    return { title: fallbackTitle, status: fallbackStatus };
  }

  const status =
    typeof payload.status === "number" && Number.isFinite(payload.status)
      ? payload.status
      : fallbackStatus;
  const title =
    typeof payload.title === "string" && payload.title.trim().length > 0
      ? payload.title
      : fallbackTitle;

  const problem: ProblemDetails = { title, status };
  if (typeof payload.type === "string") problem.type = payload.type;
  if (typeof payload.detail === "string") problem.detail = payload.detail;
  if (typeof payload.instance === "string") problem.instance = payload.instance;
  if (typeof payload.code === "string") problem.code = payload.code;

  const errors = normalizeErrors(payload.errors);
  if (errors) problem.errors = errors;
  return problem;
}

export function errorMessage(error: unknown): string {
  if (error instanceof ApiProblemError) {
    return error.problem.detail && error.problem.detail.length > 0
      ? error.problem.detail
      : error.problem.title;
  }
  return "Could not reach Tindafy. Check your connection and try again.";
}

export async function readProblem(response: Response): Promise<ProblemDetails> {
  const text = (await response.text()).trim();
  if (text.length === 0) {
    return { title: fallbackTitle, status: response.status };
  }

  try {
    return parseProblemDetails(JSON.parse(text) as unknown, response.status);
  } catch {
    return {
      title: fallbackTitle,
      status: response.status,
      detail: text.slice(0, 500),
    };
  }
}
