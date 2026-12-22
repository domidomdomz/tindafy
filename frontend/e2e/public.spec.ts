import { expect, test } from "@playwright/test";

const publicPages = [
  { path: "/", heading: "Tindafy" },
  { path: "/features", heading: /Features/i },
  { path: "/demo", heading: "Public demo" },
  { path: "/developers", heading: /Tindafy API documentation/i },
  { path: "/docs", heading: /Tindafy API documentation/i },
  { path: "/cli", heading: /Tindafy CLI/i },
  { path: "/mcp", heading: /Tindafy MCP/i },
  { path: "/contact", heading: /Contact Tindafy/i },
  { path: "/about", heading: /About/i },
  { path: "/privacy", heading: /Privacy/i },
] as const;

test.describe("public agentic surface", () => {
  for (const pageDef of publicPages) {
    test(`${pageDef.path} renders a single h1 without login`, async ({ page }) => {
      const response = await page.goto(pageDef.path);
      expect(response?.ok()).toBeTruthy();
      const h1 = page.locator("h1");
      await expect(h1).toHaveCount(1);
      await expect(h1).toContainText(pageDef.heading);
    });
  }

  test("unknown public path returns HTTP 404", async ({ page }) => {
    const response = await page.goto("/this-route-should-not-exist-e2e");
    expect(response?.status()).toBe(404);
  });

  test("markdown negotiation on /features", async ({ request }) => {
    const response = await request.get("/features", {
      headers: { Accept: "text/markdown" },
    });
    expect(response.status()).toBe(200);
    expect(response.headers()["content-type"] ?? "").toMatch(/text\/markdown/);
    const body = await response.text();
    expect(body).toMatch(/#\s+/);
  });

  test("machine-readable discovery files", async ({ request }) => {
    for (const path of ["/llms.txt", "/.well-known/api-catalog", "/openapi.json", "/robots.txt"]) {
      const response = await request.get(path);
      expect(response.status(), path).toBe(200);
    }
  });

  test("homepage has substantial prerendered text and JSON-LD", async ({ page }) => {
    const response = await page.goto("/");
    expect(response?.ok()).toBeTruthy();
    const text = await page.locator("main").innerText();
    expect(text.replace(/\s+/g, " ").trim().length).toBeGreaterThanOrEqual(500);
    const ld = page.locator('script[type="application/ld+json"]');
    await expect(ld).toHaveCount(1);
    const parsed = JSON.parse(await ld.innerText()) as {
      "@graph"?: Array<{ "@type"?: string; name?: string }>;
    };
    const nodes = parsed["@graph"] ?? [];
    const app = nodes.find((node) => node["@type"] === "SoftwareApplication");
    const org = nodes.find((node) => node["@type"] === "Organization");
    expect(app?.name).toBe("Tindafy");
    expect(org?.name).toBe("Tindafy");
  });

  test("homepage includes og:image metadata", async ({ page }) => {
    await page.goto("/");
    const ogImage = page.locator('meta[property="og:image"]');
    await expect(ogImage).toHaveAttribute("content", /opengraph-image/);
    await expect(page.locator('meta[property="og:type"]')).toHaveAttribute("content", "website");
    await expect(page.locator("html")).toHaveAttribute("lang", "en");
  });

  test("contact page has substantial content", async ({ page }) => {
    const response = await page.goto("/contact");
    expect(response?.ok()).toBeTruthy();
    const text = await page.locator("main").innerText();
    expect(text.replace(/\s+/g, " ").trim().length).toBeGreaterThanOrEqual(500);
  });

  test("/mcp answers MCP initialize and refuses SSE streams", async ({ request }) => {
    const response = await request.post("/mcp", {
      headers: { Accept: "application/json, text/event-stream" },
      data: {
        jsonrpc: "2.0",
        id: 1,
        method: "initialize",
        params: {
          protocolVersion: "2025-06-18",
          capabilities: {},
          clientInfo: { name: "e2e", version: "1.0.0" },
        },
      },
    });
    expect(response.status()).toBe(200);
    expect((await response.json()).result.serverInfo.name).toBe("tindafy");

    const stream = await request.get("/mcp", { headers: { Accept: "text/event-stream" } });
    expect(stream.status()).toBe(405);
  });

  test("robots.txt opens the public API and keeps the rest closed", async ({ request }) => {
    const body = await (await request.get("/robots.txt")).text();
    expect(body).toContain("Allow: /api/v1");
    expect(body).toContain("Disallow: /api/");
  });

  test("llms.txt includes when-to-use guidance", async ({ request }) => {
    const response = await request.get("/llms.txt");
    expect(response.status()).toBe(200);
    const body = await response.text();
    expect(body).toMatch(/When to use this/i);
    expect(body).toMatch(/Philippine retail POS/i);
  });

  test("JSON Accept on unknown public path returns problem+json", async ({ request }) => {
    const response = await request.get("/this-route-should-not-exist-json", {
      headers: { Accept: "application/json" },
    });
    expect(response.status()).toBe(404);
    expect(response.headers()["content-type"] ?? "").toMatch(/application\/problem\+json/);
    const body = (await response.json()) as { code?: string; resolution?: string };
    expect(body.code).toBe("http.not_found");
    expect(body.resolution).toMatch(/developers|openapi/i);
  });
});
