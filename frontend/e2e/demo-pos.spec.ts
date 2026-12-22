import { expect, test } from "@playwright/test";
import { addFirstCatalogProduct, demoLoginAs, openPos } from "./helpers";

test.describe.configure({ mode: "serial" });

test.describe("demo login + online POS", () => {
  test("Cashier one-click login lands in workspace", async ({ page }) => {
    await demoLoginAs(page, "Cashier");
    // Prefer the mobile/desktop header — the lg sidebar also has email but is `hidden` under 1024px.
    const header = page.locator("header");
    await expect(header.getByText(/cashier@demo\.tindafy\.local/i)).toBeVisible();
    await expect(header.getByText(/^Cashier$/)).toBeVisible();
  });

  test("online checkout produces an operational receipt", async ({ page }) => {
    await demoLoginAs(page, "Cashier");
    await openPos(page);
    await addFirstCatalogProduct(page, "Biogesic 500mg");

    await page.getByRole("button", { name: /^Pay / }).click();
    await expect(page.getByRole("heading", { name: "Take payment" })).toBeVisible();
    await page.getByRole("button", { name: /Complete ·/ }).click();

    await page.waitForURL(/\/app\/pos\/receipt\//, { timeout: 30_000 });
    await expect(page.getByRole("heading", { name: "Operational receipt" })).toBeVisible();
    await expect(page.getByText(/Biogesic 500mg/i).first()).toBeVisible();
  });
});

test.describe("offline checkout sync", () => {
  test("queues offline then flushes on reconnect", async ({ page, context }) => {
    await demoLoginAs(page, "Cashier");
    await openPos(page);
    // Ensure snapshot is cached while online before going offline.
    await expect(page.getByRole("button", { name: /Biogesic 500mg/i }).first()).toBeVisible({
      timeout: 30_000,
    });

    await context.setOffline(true);
    await expect(page.getByTestId("offline-banner")).toBeVisible();

    await addFirstCatalogProduct(page, "Alcohol 70% 500ml");
    await page.getByRole("button", { name: /^Pay / }).click();
    await expect(page.getByRole("heading", { name: "Take payment" })).toBeVisible();
    await expect(page.getByText(/Offline — this sale will queue/i)).toBeVisible();
    await page.getByRole("button", { name: /Queue offline ·/ }).click();

    await expect(page.getByTestId("offline-queue-panel")).toBeVisible({ timeout: 15_000 });
    await expect(page.getByTestId("pending-sync-count")).toContainText(/1 sale/);
    await expect(page.getByText(/Sale queued offline/i)).toBeVisible();

    await context.setOffline(false);
    await expect(page.getByTestId("offline-banner")).toBeHidden({ timeout: 15_000 });
    await expect(page.getByTestId("offline-queue-panel")).toBeHidden({ timeout: 45_000 });
    await expect(page.getByTestId("pending-sync-count")).toHaveCount(0);
  });
});
