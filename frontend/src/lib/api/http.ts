export type FetchLike = (input: string, init?: RequestInit) => Promise<Response>;

const acceptHeaders = { Accept: "application/json" };
const jsonHeaders = {
  Accept: "application/json",
  "Content-Type": "application/json",
};

export function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

export function apiRequest(
  fetchImpl: FetchLike | undefined,
  path: string,
  init: { method: "GET" | "POST" | "PUT" | "DELETE"; body?: unknown },
): Promise<Response> {
  const hasBody = Object.prototype.hasOwnProperty.call(init, "body");
  // Cold-start tracking is applied via window.fetch in ColdStartBannerHost.
  return (fetchImpl ?? fetch)(path, {
    method: init.method,
    credentials: "include",
    headers: hasBody ? jsonHeaders : acceptHeaders,
    body: hasBody ? JSON.stringify(init.body) : undefined,
  });
}
