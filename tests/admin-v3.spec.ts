import { expect, test } from "@playwright/test";
test("advanced previews support ambiguous searches and reversible review", async ({ page }) => {
  await page.goto("/admin/assistant");
  await page.getByLabel("Academic question").fill("atlas supervisor and design brief");
  await page.getByRole("button", { name: "Find answer" }).click();
  await expect(page.getByText("More than one source matches.", { exact: false })).toBeVisible();
  await page.goto("/admin/monitoring");
  await page.getByLabel("Signal category").selectOption("Academic delivery");
  await page.getByText("Late design revision").click();
  await page.getByRole("button", { name: "Mark reviewed" }).click();
  await expect(page.getByRole("button", { name: "Reopen review" })).toBeVisible();
  await page.getByRole("button", { name: "Reopen review" }).click();
  await expect(page.getByRole("button", { name: "Mark reviewed" })).toBeVisible();
});

test("modified workspaces stay within the viewport at all supported widths", async ({ page }) => {
  const paths = [
    "/admin/settings",
    "/admin/settings/permissions",
    "/admin/reports",
    "/admin/milestones",
    "/admin/assistant",
    "/admin/monitoring",
    "/admin/analytics",
    "/forbidden",
    "/session-expired",
    "/missing-page",
  ];
  const runtimeErrors: string[] = [];
  page.on("pageerror", (error) => runtimeErrors.push(error.message));
  for (const width of [390, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    for (const path of paths) {
      await page.goto(path);
      await expect(page.locator("main h1"), path).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth), path).toBe(width);
    }
  }
  expect(runtimeErrors).toEqual([]);
});
