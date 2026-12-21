import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";

test("page help follows navigation and respects roles", async ({ page }) => {
  await page.goto("/admin/dashboard");
  const trigger = page.getByRole("button", { name: "Help for this page" });
  const dialog = page.getByRole("dialog");
  await trigger.click();
  await expect(dialog).toHaveAccessibleName("How to read the overview");
  await page.keyboard.press("Control+k");
  await expect(dialog).toHaveCount(1);
  await page.keyboard.press("Escape");
  await expect(trigger).toBeFocused();
  await trigger.click();
  await dialog.getByRole("link", { name: "Go to proposal review" }).click();
  await expect(page).toHaveURL(/admin\/proposals$/);
  await expect(dialog).toHaveCount(0);
  await trigger.click();
  await expect(dialog).toHaveAccessibleName("Review a proposal");
  await dialog.getByRole("button", { name: "Close help" }).click();
  await expect(trigger).toBeFocused();
  await page.goto("/supervisor/profile");
  await page.getByRole("contentinfo").getByRole("button", { name: "Help" }).click();
  await expect(dialog).toHaveAccessibleName("Set up your faculty profile");
  await expect(dialog.getByRole("link")).toHaveCount(0);
  await expect(dialog).not.toContainText("Ctrl + K");
});
for (const width of [390, 768, 1440]) {
  test("help dimensions and focus " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.goto("/admin/dashboard");
    await expect(page.locator(".slot-summary")).toBeVisible();
    const open = page.getByRole("contentinfo").getByRole("button", { name: "Help" });
    if (width === 1440) await page.getByRole("button", { name: "Help for this page" }).click();
    else await open.click();
    const dialog = page.getByRole("dialog");
    await expect(dialog.getByRole("listitem")).toHaveCount(3);
    if (process.env.CAPNEXA_SCREENSHOTS === "1")
      await page.screenshot({
        path: "../reference/screenshots/help-" + width + ".png",
        animations: "disabled",
      });
    for (const dir of ["ltr", "rtl"]) {
      await page.evaluate((value) => (document.documentElement.dir = value), dir);
      expect(
        await dialog.evaluate(
          (el) =>
            el.scrollWidth <= el.clientWidth && el.getBoundingClientRect().right <= innerWidth,
        ),
      ).toBe(true);
      for (const control of await dialog.locator("button,a").all()) {
        const bounds = await control.boundingBox();
        expect(bounds?.width).toBeGreaterThanOrEqual(44);
        expect(bounds?.height).toBeGreaterThanOrEqual(44);
      }
      for (const sample of await dialog.locator("li,span,a,p,h2").all())
        await expectReadable(sample);
    }
    await page.keyboard.press("Escape");
    await expect(dialog).toHaveCount(0);
  });
}
