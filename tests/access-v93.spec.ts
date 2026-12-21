import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";
test("sample accounts open separate workspaces and only Admin sees submissions", async ({
  page,
}) => {
  const calls: string[] = [];
  page.on("request", (req) => {
    if (new URL(req.url()).pathname.startsWith("/api/")) calls.push(req.url());
  });
  await page.goto("/login");
  const email = page.getByLabel("University email");
  const pass = page.locator('input[name="password"]');
  const submit = page.getByRole("button", { name: "Sign In", exact: true });
  await submit.click();
  await expect(email).toBeFocused();
  await email.fill("unlisted@example.edu");
  await pass.fill("example");
  await submit.click();
  await expect(page.getByRole("alert")).toContainText("Choose a preview account");
  await expect(pass).toHaveValue("");
  await page.getByRole("button", { name: /Administrator/ }).click();
  await expect(email).toHaveValue("omar.hassan@example.edu");
  await submit.click();
  await expect(page).toHaveURL(/admin\/dashboard$/);
  const link = page.getByRole("link", { name: "Submissions", exact: true });
  await expect(link).toHaveCount(1);
  await link.click();
  await expect(page.getByRole("heading", { name: "Submission monitoring" })).toBeVisible();
  await expect(page.locator(".portal-sidebar .portal-count")).toHaveText([
    "33",
    "6",
    "10",
    "2",
    "2",
  ]);
  await page.getByRole("button", { name: "Log out" }).click();
  await expect(email).toHaveValue("");
  await page.getByRole("button", { name: /Supervisor/ }).click();
  await expect(email).toHaveValue("o.bennett@example.edu");
  await submit.click();
  await expect(page).toHaveURL(/supervisor\/profile$/);
  await expect(link).toHaveCount(0);
  await expect(page.locator(".portal-sidebar .portal-nav-item")).toHaveText(["Profile"]);
  expect(calls).toHaveLength(0);
});
for (const width of [390, 768, 1440]) {
  test("university access and recovery at " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    for (const path of ["login", "forgot-password"]) {
      await page.goto("/" + path);
      await expect(page.getByLabel("University email")).toBeVisible();
      await page.evaluate(() => document.fonts.ready.then(() => true));
      if (process.env.CAPNEXA_SCREENSHOTS === "1")
        await page.screenshot({
          path: "../reference/screenshots/" + path + "-" + width + ".png",
          animations: "disabled",
          fullPage: true,
        });
      for (const dir of ["ltr", "rtl"]) {
        await page.evaluate((d) => (document.documentElement.dir = d), dir);
        expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(
          width,
        );
        for (const control of await page.locator("main :is(a,button,input):visible").all()) {
          const box = await control.boundingBox();
          expect(box?.width).toBeGreaterThanOrEqual(44);
          expect(box?.height).toBeGreaterThanOrEqual(44);
          await expectReadable(control);
        }
      }
      for (const el of await page
        .locator(
          ".staff-accounts small,.staff-accounts p,.recovery-notice,.access-pill,.form-field label",
        )
        .all())
        await expectReadable(el);
      await page.locator("main button").first().focus();
      expect(
        await page
          .locator("main button")
          .first()
          .evaluate((el) => getComputedStyle(el).outlineStyle),
      ).toBe("solid");
    }
    await page.goto("/admin/dashboard");
    if (width < 1024) await page.getByRole("button", { name: "Open navigation" }).click();
    await page.getByRole("link", { name: "Submissions", exact: true }).click();
    await expect(page).toHaveURL(/admin\/submissions$/);
  });
}
