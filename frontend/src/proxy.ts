import { NextResponse, type NextRequest } from "next/server";

const accessCookie = "tindafy_access";
const refreshCookie = "tindafy_refresh";

function hasCookie(request: NextRequest, name: string): boolean {
  const value = request.cookies.get(name)?.value;
  return typeof value === "string" && value.length > 0;
}

export function proxy(request: NextRequest) {
  const { pathname } = request.nextUrl;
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
  matcher: ["/app", "/app/:path*"],
};
