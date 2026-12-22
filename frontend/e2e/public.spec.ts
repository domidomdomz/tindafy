import { expect, test } from "@playwright/test";

const publicPages = [
  { path: "/", heading: "Tindafy" },
  { path: "/features", heading: /Features/i },
  { path: "/demo", heading: "Public demo" },
  { path: "/developers", heading: /Tindafy API/i },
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
    const parsed = JSON.parse(await ld.innerText()) as { name?: string; "@type"?: string };
    expect(parsed["@type"]).toBe("SoftwareApplication");
    expect(parsed.name).toBe("Tindafy");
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
