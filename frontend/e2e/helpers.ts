import { expect, type Page } from "@playwright/test";

/** One-click demo login via the public sandbox (sets HttpOnly cookies through Next proxy). */
export async function demoLoginAs(page: Page, role: "Owner" | "Manager" | "Cashier" | "Inventory") {
  await page.goto("/demo");
  await expect(page.getByRole("heading", { level: 1, name: "Public demo" })).toBeVisible();
  await page.getByRole("button", { name: `Enter as ${role}` }).click();
  await page.waitForURL(/\/app(\/|$)/, { timeout: 30_000 });
  await expect(page.getByRole("navigation", { name: "Workspace" }).first()).toBeVisible();
}

export async function openPos(page: Page) {
  const nav = page.getByRole("navigation", { name: "Workspace" }).first();
  await nav.getByRole("link", { name: "POS" }).click();
  await page.waitForURL(/\/app\/pos/);
  await expect(page.getByRole("heading", { name: "POS" })).toBeVisible();
  await expect(page.getByText("Loading catalog…")).toBeHidden({ timeout: 30_000 });
}

export async function addFirstCatalogProduct(page: Page, productName = "Biogesic 500mg") {
  const product = page.getByRole("button", { name: new RegExp(productName, "i") }).first();
  await expect(product).toBeVisible({ timeout: 30_000 });
  await product.click();
  await expect(page.getByText(productName).first()).toBeVisible();
}
