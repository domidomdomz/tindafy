import { expect, test } from "@playwright/test";

test.describe("cold-start banner", () => {
  test("shows Waking demo server… when /api is slow", async ({ page }) => {
    // Hold the request past the 2.5s threshold with enough slack for the assertion.
    await page.route("**/api/**", async (route) => {
      await new Promise((resolve) => setTimeout(resolve, 6_000));
      await route.fulfill({
        status: 503,
        contentType: "application/problem+json",
        body: JSON.stringify({
          title: "Service Unavailable",
          status: 503,
          detail: "Simulated cold start for E2E.",
        }),
      });
    });

    await page.goto("/demo");
    await expect(page.getByRole("heading", { name: "Public demo" })).toBeVisible();
    await page.getByRole("button", { name: /Enter as Owner/i }).click();
    await expect(page.getByTestId("cold-start-banner")).toBeVisible({ timeout: 10_000 });
    await expect(page.getByText("Waking demo server…")).toBeVisible();
  });
});
