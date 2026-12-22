import {
  markdownForPublicRoute,
  normalizePublicPath,
  notFoundHtml,
  notFoundMarkdown,
  PUBLIC_MARKDOWN_ROUTES,
} from "./markdown-pages";
import {
  notAcceptableProblem,
  notFoundProblem,
  publicProblemJson,
} from "./problem";

export { PUBLIC_MARKDOWN_ROUTES };

const MARKDOWN_TYPE = "text/markdown";
const HTML_TYPE = "text/html";
const JSON_TYPE = "application/json";
const PROBLEM_JSON_TYPE = "application/problem+json";
const ANY_TYPE = "*/*";
const PROBLEM_CONTENT_TYPE = "application/problem+json; charset=utf-8";

export type AgenticDecision =
  | {
      kind: "markdown";
      status: 200;
      body: string;
      contentType: "text/markdown; charset=utf-8";
      vary: "Accept";
    }
  | {
      kind: "not_found";
      status: 404;
      body: string;
      contentType:
        | "text/markdown; charset=utf-8"
        | "text/html; charset=utf-8"
        | "application/problem+json; charset=utf-8";
      vary: "Accept";
    }
  | {
      kind: "not_acceptable";
      status: 406;
      body: string;
      contentType: "text/plain; charset=utf-8" | "application/problem+json; charset=utf-8";
      vary: "Accept";
    }
  | { kind: "passthrough" };

type MediaRange = {
  type: string;
  q: number;
};

export function isPassthroughPath(pathname: string): boolean {
  const path = normalizePublicPath(pathname);
  if (path.startsWith("/_next")) return true;
  if (path.startsWith("/api/")) return true;
  if (path === "/api") return true;
  if (path.startsWith("/icons/")) return true;
  if (path.startsWith("/.well-known/")) return true;

  const staticFiles = new Set([
    "/openapi.json",
    "/llms.txt",
    "/robots.txt",
    "/sitemap.xml",
    "/favicon.ico",
    "/manifest.webmanifest",
    "/sw.js",
    "/opengraph-image",
  ]);
  if (staticFiles.has(path)) return true;

  return false;
}

function parseAccept(header: string | null): MediaRange[] {
  if (!header || !header.trim()) {
    return [{ type: ANY_TYPE, q: 1 }];
  }

  return header
    .split(",")
    .map((part) => part.trim())
    .filter(Boolean)
    .map((part) => {
      const [rawType, ...params] = part.split(";").map((p) => p.trim());
      let q = 1;
      for (const param of params) {
        const [key, value] = param.split("=").map((p) => p.trim());
        if (key === "q" && value) {
          const parsed = Number.parseFloat(value);
          if (!Number.isNaN(parsed)) q = parsed;
        }
      }
      return { type: rawType.toLowerCase(), q };
    })
    .sort((a, b) => b.q - a.q);
}

function matchesType(range: string, type: string): boolean {
  if (range === ANY_TYPE || range === "*") return true;
  if (range === type) return true;
  if (range.endsWith("/*")) {
    const prefix = range.slice(0, -1);
    return type.startsWith(prefix);
  }
  return false;
}

function qualityFor(accept: MediaRange[], type: string): number | null {
  for (const range of accept) {
    if (matchesType(range.type, type)) return range.q;
  }
  return null;
}

function jsonQuality(accept: MediaRange[]): number | null {
  const problemQ = qualityFor(accept, PROBLEM_JSON_TYPE);
  const jsonQ = qualityFor(accept, JSON_TYPE);
  if (problemQ === null && jsonQ === null) return null;
  return Math.max(problemQ ?? 0, jsonQ ?? 0);
}

function isWorkspaceOrAuthPath(pathname: string): boolean {
  const path = normalizePublicPath(pathname);
  return (
    path === "/app" ||
    path.startsWith("/app/") ||
    path === "/login" ||
    path === "/register"
  );
}

function prefersOver(
  preferred: number | null,
  ...others: Array<number | null>
): boolean {
  if (preferred === null || preferred <= 0) return false;
  return others.every((q) => q === null || q <= 0 || preferred > q);
}

/**
 * Decide how the Next proxy should answer a public GET for agentic HTTP behavior.
 */
export function decidePublicAgenticResponse(input: {
  pathname: string;
  accept: string | null;
}): AgenticDecision {
  const pathname = normalizePublicPath(input.pathname);

  if (isPassthroughPath(pathname) || isWorkspaceOrAuthPath(pathname)) {
    return { kind: "passthrough" };
  }

  const accept = parseAccept(input.accept);
  const markdownQ = qualityFor(accept, MARKDOWN_TYPE);
  const htmlQ = qualityFor(accept, HTML_TYPE);
  const anyQ = qualityFor(accept, ANY_TYPE);
  const jsonQ = jsonQuality(accept);

  const supportsMarkdown = markdownQ !== null && markdownQ > 0;
  const supportsHtml = (htmlQ !== null && htmlQ > 0) || (anyQ !== null && anyQ > 0);
  const supportsJson = jsonQ !== null && jsonQ > 0;

  if (!supportsMarkdown && !supportsHtml && !supportsJson) {
    return {
      kind: "not_acceptable",
      status: 406,
      body: "Not Acceptable. Supported types: text/html, text/markdown, application/json.",
      contentType: "text/plain; charset=utf-8",
      vary: "Accept",
    };
  }

  const preferJson = prefersOver(jsonQ, markdownQ, htmlQ, anyQ);
  const preferMarkdown =
    supportsMarkdown &&
    !preferJson &&
    (htmlQ === null || htmlQ <= 0 || (markdownQ as number) > (htmlQ ?? 0));

  const markdownBody = markdownForPublicRoute(pathname);
  const isKnownPublic = markdownBody !== null;

  if (preferJson && !isKnownPublic) {
    return {
      kind: "not_found",
      status: 404,
      body: publicProblemJson(notFoundProblem()),
      contentType: PROBLEM_CONTENT_TYPE,
      vary: "Accept",
    };
  }

  if (preferJson && isKnownPublic) {
    return {
      kind: "not_acceptable",
      status: 406,
      body: publicProblemJson(notAcceptableProblem()),
      contentType: PROBLEM_CONTENT_TYPE,
      vary: "Accept",
    };
  }

  if (preferMarkdown && isKnownPublic && markdownBody) {
    return {
      kind: "markdown",
      status: 200,
      body: markdownBody,
      contentType: "text/markdown; charset=utf-8",
      vary: "Accept",
    };
  }

  if (!isKnownPublic) {
    if (preferMarkdown) {
      return {
        kind: "not_found",
        status: 404,
        body: notFoundMarkdown(),
        contentType: "text/markdown; charset=utf-8",
        vary: "Accept",
      };
    }

    return {
      kind: "not_found",
      status: 404,
      body: notFoundHtml(),
      contentType: "text/html; charset=utf-8",
      vary: "Accept",
    };
  }

  return { kind: "passthrough" };
}
