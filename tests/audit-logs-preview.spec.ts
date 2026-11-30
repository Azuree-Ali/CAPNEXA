import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";

test("security preview filters, clears, paginates, and restores focus after details", async ({
  page,
}) => {
  await page.goto("/admin/audit-logs");
  await expect(page.getByText("27 records")).toBeVisible();
  await expect(page.getByText(/Demonstration data/)).toBeVisible();
  const first = page.getByRole("button", { name: /record 1327$/ });
  await first.focus();
  await page.keyboard.press("Enter");
  const dialog = page.getByRole("dialog", { name: "Sign-in failed" });
  await expect(dialog).toContainText("invalid_credentials");
  await expect(dialog.getByRole("button", { name: "Close details" })).toBeFocused();
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({
      path: test.info().outputPath("security-details.png"),
      animations: "disabled",
    });
  }
  await page.keyboard.press("Escape");
  await expect(dialog).toHaveCount(0);
  await expect(first).toBeFocused();

  await page.getByRole("button", { name: "Next", exact: true }).click();
  await expect(page.getByText("Page 2 of 2")).toBeVisible();
  await expect(page.getByRole("button", { name: /record 1327$/ })).toHaveCount(0);
  await page.getByLabel("User ID").fill("user-014");
  await page.getByLabel("Outcome").selectOption("Failure");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect(page.getByText("5 records")).toBeVisible();
  await expect(page.getByRole("cell", { name: "Success", exact: true })).toHaveCount(0);

  await page.getByLabel("User ID").fill("unknown-user");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect(page.getByText("No audit records match these filters.")).toBeVisible();
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({ path: test.info().outputPath("security-empty.png") });
  }
  await page.getByRole("button", { name: "Clear filters" }).click();
  await expect(page.getByText("27 records")).toBeVisible();
  await expect(page.getByLabel("User ID")).toHaveValue("");
});

test("activity preview supports keyboard tabs, the action catalog, exact entities, and UTC dates", async ({
  page,
}) => {
  await page.goto("/admin/audit-logs");
  const security = page.getByRole("tab", { name: "Security logs" });
  const activity = page.getByRole("tab", { name: "Activity logs" });
  await security.focus();
  await page.keyboard.press("ArrowRight");
  await expect(activity).toBeFocused();
  await expect(security).toHaveAttribute("aria-selected", "true");
  await page.keyboard.press("Enter");
  await expect(activity).toHaveAttribute("aria-selected", "true");
  await expect(page.getByText("24 records")).toBeVisible();

  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({ path: test.info().outputPath("activity-1440.png") });
  }
  await page.getByLabel("From date (UTC)").fill("2026-11-30");
  await page.getByLabel("To date (UTC)").fill("2026-11-29");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect(page.getByRole("alert")).toContainText("The end date");
  await expect(page.getByText("24 records")).toBeVisible();
  await page.getByLabel("To date (UTC)").fill("2026-11-30");
  await page
    .getByRole("combobox", { name: "Action", exact: true })
    .selectOption("SupervisorAssigned");
  await page.getByLabel("Entity type").fill("Project");
  await page.getByLabel("Entity ID").fill("42");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect(page.getByText("2 records")).toBeVisible();
  await page.getByRole("button", { name: /record 824$/ }).click();
  await expect(page.getByRole("dialog")).toContainText("Supervisor assigned to project.");
});

for (const width of [390, 768, 1440]) {
  test(`audit layouts, contrast and targets at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.goto("/admin/audit-logs");
    const workspace = page.locator(".audit-workspace");
    const table = workspace.getByRole("table");
    await expect(table).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
    for (const sample of [
      workspace.getByRole("heading", { level: 1 }),
      workspace.getByText(/Demonstration data/),
      workspace.getByRole("tab", { name: "Security logs" }),
      workspace.getByRole("button", { name: "Apply filters" }),
      table.getByText("Failure", { exact: true }).first(),
      table.getByText("Success", { exact: true }).first(),
      table.getByRole("rowheader").first(),
    ])
      await expectReadable(sample);

    const controls = workspace.locator("button:not(:disabled), input, select:not(:disabled)");
    for (const control of await controls.all()) {
      const bounds = await control.boundingBox();
      expect(bounds?.width).toBeGreaterThanOrEqual(44);
      expect(bounds?.height).toBeGreaterThanOrEqual(44);
    }

    const refresh = workspace.getByRole("button", { name: "Refresh" });
    await page.keyboard.press("Tab");
    await refresh.focus();
    expect(await refresh.evaluate((el) => getComputedStyle(el).outlineStyle)).toBe("solid");
    if (process.env.CAPNEXA_SCREENSHOTS === "1") {
      await refresh.blur();
      await page.evaluate(() => window.scrollTo(0, 0));
      await page.screenshot({ path: test.info().outputPath(`security-${width}.png`) });
    }
    await workspace.getByRole("button", { name: /record 1327$/ }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toBeVisible();
    expect(await dialog.evaluate((element) => getComputedStyle(element).animationName)).toBe(
      "none",
    );
    await page.keyboard.press("Escape");
    await expect(dialog).toHaveCount(0);
    await page.evaluate(() => {
      document.documentElement.dir = "rtl";
    });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
    await expect(table).toBeVisible();
  });
}
