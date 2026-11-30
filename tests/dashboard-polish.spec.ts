import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";

test("role navigation and priority links remain usable across viewport and motion preferences", async ({
  page,
}) => {
  await page.goto("/admin/dashboard");
  const priorities = page.getByRole("region", { name: "Operational priorities" });
  const links = priorities.getByRole("link");
  const snapshot = page.getByRole("region", { name: "Cohort snapshot" });
  await expect(snapshot).toContainText("12 Dec 2025");

  for (const width of [390, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await expect(priorities).toBeVisible();
    await expect(links).toHaveCount(3);
    await expect(page.getByRole("link", { name: "Review proposals" })).toHaveAttribute(
      "href",
      "/admin/proposals",
    );
    await expect(page.getByRole("link", { name: "Open assignment queue" })).toHaveAttribute(
      "href",
      "/admin/assignments",
    );
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
    for (const sample of [
      page.getByRole("heading", { level: 1 }),
      priorities.getByRole("heading", { level: 2 }),
      priorities.getByRole("heading", { level: 3 }).first(),
      priorities.getByRole("status").first(),
      snapshot.getByText(/12 Dec 2025/),
    ])
      await expectReadable(sample);
    for (const link of await links.all()) {
      const size = await link.boundingBox();
      expect(size?.height).toBeGreaterThanOrEqual(44);
      expect(size?.width).toBeGreaterThanOrEqual(44);
      await expectReadable(link);
    }
    expect(
      await page
        .getByRole("heading", { level: 1 })
        .evaluate((el) => getComputedStyle(el).animationName),
    ).toBe("none");
    if (process.env.CAPNEXA_SCREENSHOTS === "1") {
      await page.screenshot({
        path: test.info().outputPath(`overview-preview-${width}.png`),
        animations: "disabled",
      });
    }
    await page.evaluate(() => {
      document.documentElement.dir = "rtl";
    });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
      width,
    );
    await page.evaluate(() => {
      document.documentElement.dir = "ltr";
    });
  }

  await page.keyboard.press("Tab");
  await links.first().focus();
  expect(await links.first().evaluate((el) => getComputedStyle(el).outlineStyle)).toBe("solid");
  const activeNav = page
    .getByRole("navigation", { name: "Admin navigation" })
    .getByRole("link", { name: "Overview" });
  await expect(activeNav).toHaveAttribute("aria-current", "page");
  for (const [name, path] of [
    ["Review proposals", "/admin/proposals"],
    ["Open assignment queue", "/admin/assignments"],
    ["View audit logs", "/admin/audit-logs"],
  ]) {
    await priorities.getByRole("link", { name }).click();
    await expect(page).toHaveURL(path);
    await activeNav.click();
    await expect(priorities).toBeVisible();
  }
  await page.goto("/supervisor/profile");
  await expect(
    page
      .getByRole("navigation", { name: "Supervisor navigation" })
      .getByRole("link", { name: "Profile" }),
  ).toHaveAttribute("aria-current", "page");
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({
      path: test.info().outputPath("supervisor-profile.png"),
      animations: "disabled",
    });
  }
  await page.goto("/login");
  const brandHeading = page.getByRole("heading", { name: "Your Capstone Journey, Connected" });
  await expect(brandHeading).toHaveText("Your Capstone Journey, Connected");
  await expect(brandHeading).toHaveCSS("animation-name", "none");
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({ path: test.info().outputPath("sign-in.png"), animations: "disabled" });
  }
  await page.emulateMedia({ reducedMotion: "no-preference" });
  await expect(brandHeading).toHaveCSS("animation-name", "capnexa-heading-enter");
  await expect(page.locator('.constellation circle[r="9"]')).toHaveCSS("animation-name", "none");
});
