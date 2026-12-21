import { readFile } from "node:fs/promises";
import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";

test("role navigation and priority links remain usable across viewport and motion preferences", async ({
  page,
}) => {
  await page.goto("/admin/dashboard");
  const priorities = page.getByRole("region", { name: "Operational priorities" });
  const links = priorities.getByRole("link");
  const snapshot = page.getByRole("region", { name: "Cohort snapshot" });
  await expect(snapshot).toContainText("Directory totals");

  for (const width of [390, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await expect(priorities).toBeVisible();
    await expect(links).toHaveCount(3);
    for (const control of await page.locator(".admin-dashboard :is(a,button)").all()) {
      const box = await control.boundingBox();
      expect(box?.height).toBeGreaterThanOrEqual(44);
      expect(box?.width).toBeGreaterThanOrEqual(44);
      await expectReadable(control);
    }
    for (const sample of await page
      .locator(
        ".admin-dashboard :is(small,time,.slot-summary,.dashboard-heading p,.dashboard-context,.faculty-initials),.portal-sidebar .portal-count:visible",
      )
      .all())
      await expectReadable(sample);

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
      snapshot.getByText(/Directory totals/),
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

test("one admin snapshot links to current records and hides old workspaces", async ({ page }) => {
  await page.goto("/admin/dashboard");
  const counts = page.locator(".portal-sidebar .portal-count");
  await expect(counts).toHaveText(["33", "6", "10", "2", "2"]);
  await expect(page.locator(".dashboard-metrics strong")).toHaveText(["33", "6", "10"]);
  await expect(page.locator(".slot-summary")).toContainText("10 of 13 slots filled · 3 available");
  await expect(page.locator(".faculty-rows li")).toHaveCount(5);
  const ready = page.waitForEvent("download");
  await page.getByRole("button", { name: "Export preview" }).click();
  const download = await ready;
  const csv = await readFile(await download.path(), "utf8");
  expect(csv.trim().split("\r\n").slice(1)).toEqual([
    '"Students","33"',
    '"Supervisors","6"',
    '"Projects","10"',
    '"Proposal review","2"',
    '"Supervisor assignment","2"',
  ]);
  await page.getByRole("button", { name: "Refresh overview" }).click();
  await expect(counts).toHaveText(["33", "6", "10", "2", "2"]);
  await page.getByRole("link", { name: /Library Lens/ }).click();
  await expect(page).toHaveURL(/proposals\?detail=2$/);
  await expect(page.locator("main h1")).toHaveText("Library Lens");
  await expect(page.getByRole("button", { name: "Approve proposal" })).toBeVisible();
  await page.goBack();
  await page.getByRole("link", { name: /Campus Maps/ }).click();
  await expect(page.getByRole("button", { name: "Campus Maps" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Studio Scheduler" })).toHaveCount(0);
  await expect(counts).toHaveText(["33", "6", "10", "2", "2"]);
  await page.goBack();
  await page.getByRole("link", { name: /Olivia Bennett/ }).click();
  await expect(page.locator("main h1")).toHaveText("Olivia Bennett");
  await page.goto("/admin/supervisors/olivia-bennett");
  await expect(page).toHaveURL(/supervisors\?detail=1$/);
  for (const path of ["students", "supervisors", "proposals", "assignments"]) {
    await page.goto("/admin/" + path);
    await expect(page.locator("main h1")).toBeVisible();
    await expect(
      page.locator(
        "a[href*='preview-tools'],a[href*='olivia-bennett'],a[href*='proposals/review'],a[href*='recommendations'],.portal-unavailable",
      ),
    ).toHaveCount(0);
  }
  await page.setViewportSize({ width: 390, height: 844 });
  await page.getByRole("button", { name: "Open navigation" }).click();
  await expect(page.locator(".portal-drawer .portal-count")).toHaveText([
    "33",
    "6",
    "10",
    "2",
    "2",
  ]);
});
