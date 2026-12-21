import { test, expect } from "@playwright/test";
import { expectReadable } from "./support/contrast";
test("only approved assigned projects link to existing people and retain filters", async ({
  page,
}) => {
  await page.goto("/admin/projects");
  await expect(page.locator("tbody tr")).toHaveCount(5);
  await expect(page.locator("main")).not.toContainText(
    /Library Lens|Campus Maps|Lab Inventory|Studio Scheduler|Stage|Progress/,
  );
  await page.getByLabel("Team code").fill("atl");
  await page.getByRole("button", { name: "Search", exact: true }).click();
  await page.getByRole("link", { name: "Campus Atlas" }).click();
  await expect(page.getByText("Team lead", { exact: true })).toBeVisible();
  for (const [name, id] of [
    ["Alex Morgan", "alex-morgan"],
    ["Maya Chen", "maya-chen"],
    ["Olivia Bennett", "1"],
  ]) {
    await page.locator("main").getByRole("link", { name }).click();
    await expect(page).toHaveURL(new RegExp("detail=" + id + "$"));
    await expect(page.locator("main h1")).toHaveText(name);
    await page.goBack();
    await expect(page.locator("h1")).toHaveText("Campus Atlas");
  }
  await page.goBack();
  await expect(page.getByLabel("Team code")).toHaveValue("atl");
  await page.getByLabel("Project title").fill("Library");
  await page.getByRole("button", { name: "Search", exact: true }).click();
  await expect(page.getByText(/No assigned projects/)).toBeVisible();
  for (const id of ["0", "bad", "999", "2", "3", "4"]) {
    await page.goto("/admin/projects/" + id);
    await expect(page.getByText(/Project not found/)).toBeVisible();
  }
});
test("Admin removal includes direct routes and search, Supervisor retained", async ({ page }) => {
  await page.goto("/admin/dashboard");
  await expect(page.getByText("Cohort snapshot")).toBeVisible();
  await expect(page.locator("body")).not.toContainText(
    /Lifecycle stage distribution|Overdue milestones|Upcoming deadlines/,
  );
  for (const segment of ["settings", "reports", "milestones", "evaluations"]) {
    await expect(page.locator('a[href^="/admin/' + segment + '"]')).toHaveCount(0);
    await page.getByRole("combobox").first().fill(segment);
    await expect(page.getByRole("option", { name: new RegExp(segment, "i") })).toHaveCount(0);
  }
  for (const path of [
    "settings",
    "settings/permissions",
    "reports",
    "milestones",
    "milestones/timeline",
    "evaluations",
    "stages",
  ]) {
    await page.goto("/admin/" + path);
    await expect(page.getByRole("heading", { name: "Page not found" })).toBeVisible();
  }
  await page.goto("/supervisor/profile");
  await expect(page.locator(".portal-sidebar .portal-nav-item")).toHaveText(["Profile"]);
  await expect(page.locator(".portal-sidebar .portal-nav-item")).toHaveAttribute(
    "href",
    "/supervisor/profile",
  );
});
test("preview name reflects across shell and profile", async ({ page }) => {
  await page.goto("/admin/profile");
  await page.getByLabel("First name").fill("Amal");
  await page.getByRole("button", { name: "Save name" }).click();
  await expect(page.locator(".portal-topbar .portal-user-text strong")).toHaveText("Amal Hassan");
  await expect(page.locator(".portal-sidebar .portal-user-text strong")).toHaveText("Amal Hassan");
});
for (const width of [390, 768, 1440])
  test("v9 accessibility and screenshots " + width, async ({ page }) => {
    test.setTimeout(90000);
    await page.setViewportSize({ width, height: 960 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    for (const [path, ready] of [
      ["projects", "Campus Atlas"],
      ["projects/7", "Team members"],
      ["profile", "Save name"],
      ["dashboard", "Cohort snapshot"],
    ]) {
      await page.goto("/admin/" + path);
      await expect(page.locator("main")).toContainText(ready);
      await page.evaluate(() => document.fonts.ready.then(() => true));
      if (process.env.CAPNEXA_SCREENSHOTS === "1") {
        await page.screenshot({
          path: "../reference/screenshots/" + path.replace("/7", "-detail") + "-" + width + ".png",
          fullPage: true,
          animations: "disabled",
        });
        if (width === 1440 && path === "dashboard")
          await page
            .locator(".portal-sidebar")
            .screenshot({ path: "../reference/screenshots/sidebar.png" });
      }
      for (const dir of ["ltr", "rtl"]) {
        await page.evaluate((d) => {
          document.documentElement.dir = d;
        }, dir);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
          width,
        );
        for (const el of await page
          .locator(":is(.admin-record,.projects-directory) :is(button,input,a):visible")
          .all()) {
          const box = await el.boundingBox();
          expect(box?.height).toBeGreaterThanOrEqual(44);
          expect(box?.width).toBeGreaterThanOrEqual(44);
          await expectReadable(el);
        }
      }
      await page.keyboard.press("Tab");
      const first = page.locator("main :is(input,a,button)").first();
      await first.focus();
      expect(await first.evaluate((el) => getComputedStyle(el).outlineStyle)).toBe("solid");
    }
  });
