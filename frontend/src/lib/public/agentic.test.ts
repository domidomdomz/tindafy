import { describe, expect, it } from "vitest";
import {
  decidePublicAgenticResponse,
  isPassthroughPath,
  PUBLIC_MARKDOWN_ROUTES,
  type AgenticDecision,
} from "./agentic";

function decision(
  pathname: string,
  accept: string | null,
): AgenticDecision {
  return decidePublicAgenticResponse({ pathname, accept });
}

describe("decidePublicAgenticResponse", () => {
  it("serves markdown for public routes when Accept prefers text/markdown", () => {
    const result = decision("/", "text/markdown");
    expect(result.kind).toBe("markdown");
    if (result.kind === "markdown") {
      expect(result.status).toBe(200);
      expect(result.body).toContain("# Tindafy");
      expect(result.contentType).toBe("text/markdown; charset=utf-8");
      expect(result.vary).toBe("Accept");
    }
  });

  it("serves markdown for each documented public route", () => {
    for (const path of PUBLIC_MARKDOWN_ROUTES) {
      const result = decision(path, "text/markdown, text/html;q=0.9");
      expect(result.kind, path).toBe("markdown");
    }
  });

  it("passes through when Accept prefers HTML", () => {
    expect(decision("/", "text/html,application/xhtml+xml").kind).toBe("passthrough");
    expect(decision("/features", "text/html").kind).toBe("passthrough");
  });

  it("returns 406 when Accept lists only unsupported types", () => {
    const result = decision("/", "application/xml");
    expect(result).toEqual({
      kind: "not_acceptable",
      status: 406,
      body: "Not Acceptable. Supported types: text/html, text/markdown.",
      contentType: "text/plain; charset=utf-8",
      vary: "Accept",
    });
  });

  it("returns a real markdown 404 for unknown public paths", () => {
    const result = decision("/this-page-does-not-exist", "text/markdown");
    expect(result.kind).toBe("not_found");
    if (result.kind === "not_found") {
      expect(result.status).toBe(404);
      expect(result.contentType).toBe("text/markdown; charset=utf-8");
      expect(result.vary).toBe("Accept");
      expect(result.body.length).toBeGreaterThan(20);
      expect(result.body).toMatch(/llms\.txt|\/developers|sitemap/i);
    }
  });

  it("returns an HTML 404 decision for unknown paths when markdown is not preferred", () => {
    const result = decision("/missing-route", "text/html");
    expect(result.kind).toBe("not_found");
    if (result.kind === "not_found") {
      expect(result.status).toBe(404);
      expect(result.contentType).toBe("text/html; charset=utf-8");
      expect(result.body).toContain("404");
    }
  });

  it("does not treat workspace or auth paths as public markdown pages", () => {
    expect(decision("/app", "text/markdown").kind).toBe("passthrough");
    expect(decision("/login", "text/markdown").kind).toBe("passthrough");
    expect(decision("/register", "text/markdown").kind).toBe("passthrough");
  });
});

describe("isPassthroughPath", () => {
  it("skips Next internals, API, and static assets", () => {
    expect(isPassthroughPath("/_next/static/chunk.js")).toBe(true);
    expect(isPassthroughPath("/api/health")).toBe(true);
    expect(isPassthroughPath("/openapi.json")).toBe(true);
    expect(isPassthroughPath("/llms.txt")).toBe(true);
    expect(isPassthroughPath("/.well-known/api-catalog")).toBe(true);
    expect(isPassthroughPath("/robots.txt")).toBe(true);
    expect(isPassthroughPath("/icons/tindafy-192.png")).toBe(true);
    expect(isPassthroughPath("/features")).toBe(false);
  });
});
