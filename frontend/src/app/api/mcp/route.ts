import { handleMcpPost, isAllowedMcpOrigin, mcpError } from "@/lib/mcp/server";
import { siteUrl } from "@/lib/public/seo";

export const maxDuration = 60;

export async function POST(request: Request): Promise<Response> {
  const allowed = [siteUrl(), new URL(request.url).origin];
  if (!isAllowedMcpOrigin(request.headers.get("origin"), allowed)) {
    return mcpError(403, "Origin is not allowed.");
  }

  const apiOrigin =
    process.env.TINDAFY_API_ORIGIN?.trim().replace(/\/$/, "") || "http://localhost:5080";
  return handleMcpPost(request, {
    apiOrigin,
    clientAddress: request.headers.get("x-forwarded-for")?.split(",")[0].trim(),
  });
}

/** Stateless server: no standalone SSE stream (GET) and no session to end (DELETE). */
function methodNotAllowed(): Response {
  return mcpError(405, "Method not allowed. Send JSON-RPC messages with POST.", { Allow: "POST" });
}

export { methodNotAllowed as GET, methodNotAllowed as DELETE };
