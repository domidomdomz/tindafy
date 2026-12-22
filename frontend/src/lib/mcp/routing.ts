/** `/mcp` is a page for browsers and the protocol endpoint for MCP clients. */
export function isMcpProtocolRequest(
  pathname: string,
  method: string,
  accept: string | null,
): boolean {
  if (pathname.replace(/\/+$/, "") !== "/mcp") return false;
  if (method !== "GET" && method !== "HEAD") return true;
  const value = accept?.toLowerCase() ?? "";
  return value.includes("text/event-stream") && !value.includes("text/html");
}
