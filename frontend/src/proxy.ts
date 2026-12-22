import { NextResponse, type NextRequest } from "next/server";
import { isMcpProtocolRequest } from "@/lib/mcp/routing";
import { decidePublicAgenticResponse, isPassthroughPath } from "@/lib/public/agentic";

const accessCookie = "tindafy_access";
const refreshCookie = "tindafy_refresh";

function hasCookie(request: NextRequest, name: string): boolean {
  const value = request.cookies.get(name)?.value;
  return typeof value === "string" && value.length > 0;
}

function agenticResponse(decision: Exclude<
  ReturnType<typeof decidePublicAgenticResponse>,
  { kind: "passthrough" }
>) {
  return new NextResponse(decision.body, {
    status: decision.status,
    headers: {
      "Content-Type": decision.contentType,
      Vary: decision.vary,
      "Cache-Control": "public, max-age=0, must-revalidate",
    },
  });
}

export function proxy(request: NextRequest) {
  const { pathname } = request.nextUrl;
  const method = request.method.toUpperCase();

  if (isMcpProtocolRequest(pathname, method, request.headers.get("accept"))) {
    return NextResponse.rewrite(new URL("/api/mcp", request.url));
  }

  if (method === "GET" || method === "HEAD") {
    if (!isPassthroughPath(pathname)) {
      const decision = decidePublicAgenticResponse({
        pathname,
        accept: request.headers.get("accept"),
      });

      if (decision.kind !== "passthrough") {
        if (method === "HEAD") {
          return new NextResponse(null, {
            status: decision.status,
            headers: {
              "Content-Type": decision.contentType,
              Vary: decision.vary,
              "Cache-Control": "public, max-age=0, must-revalidate",
            },
          });
        }
        return agenticResponse(decision);
      }
    }
  }

  const inWorkspace = pathname === "/app" || pathname.startsWith("/app/");
  const signedIn = hasCookie(request, accessCookie) || hasCookie(request, refreshCookie);

  if (inWorkspace && !signedIn) {
    const url = request.nextUrl.clone();
    url.pathname = "/login";
    url.search = "";
    url.searchParams.set("next", pathname);
    return NextResponse.redirect(url);
  }

  return NextResponse.next();
}

export const config = {
  matcher: [
    /*
     * Include `/` explicitly — a single `/:path*` style group does not match the root.
     * Skip Next internals and common static file extensions.
     */
    "/",
    "/((?!_next/static|_next/image|.*\\.(?:png|jpg|jpeg|gif|webp|svg|ico|css|js|map|webmanifest)$).*)",
  ],
};
