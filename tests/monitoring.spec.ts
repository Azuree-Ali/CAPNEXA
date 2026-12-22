import { test, expect } from "@playwright/test";
import { expectReadable } from "./support/contrast";
import { submissionsContent as copy } from "../src/features/submissions/content/submissions.content";
import { operationsPreview as seed } from "../src/features/dashboard/content/operationsPreview.content";

test("uploads have unique versions and reference assigned projects", () => {
  const files = copy.records;
  expect(new Set(files.map((f) => f.submissionId)).size).toBe(files.length);
  expect(new Set(files.map((f) => [f.projectId, f.milestoneId, f.version].join("/"))).size).toBe(
    files.length,
  );
  const assigned = seed.supervisors.flatMap((s) => s.assignedProjects.map((p) => p.projectId));
  expect(new Set(files.map((f) => f.projectId))).toEqual(new Set(assigned));
});
for (const width of [390, 768, 1440])
  test("Monitoring queues and inspector " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.goto("/admin/submissions");
    await expect(page.getByText("11 documents", { exact: true })).toBeVisible();
    await expect(page.locator(".file-grid tbody tr")).toHaveCount(5);
    await page.getByRole("button", { name: "Next", exact: true }).click();
    await expect(page.getByText("Page 2 of 3")).toBeVisible();
    await expect(page.locator("main")).not.toContainText(
      /Stage|AI similarity|AI in progress|Latest versions only|File & version/,
    );
    await page.getByRole("button", { name: /Changes requested/ }).click();
    await expect(page.locator(".file-grid tbody tr")).toHaveCount(2);
    await page.getByLabel(copy.search).fill("ATL");
    await expect(page.getByText(copy.empty)).toBeVisible();
    await page.getByRole("button", { name: copy.clear }).click();
    await page.getByLabel(copy.search).fill("ATL");
    await expect(page.getByText("2 documents", { exact: true })).toBeVisible();
    await page.getByRole("button", { name: /Awaiting review/ }).click();
    await expect(page.getByText("1 document", { exact: true })).toBeVisible();
    await expect(page.locator(".file-grid")).toContainText("Version 2");
    await expect(page.locator(".file-grid")).not.toContainText("Version 1");
    for (const badge of await page.locator(".file-grid [data-state]").all())
      await expectReadable(badge);
    const file = page.getByRole("button", { name: /Atlas design brief/ });
    await file.click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toContainText("Olivia Bennett");
    for (const link of await dialog.locator("dd a").all()) {
      await link.hover();
      await expectReadable(link);
      expect(await link.evaluate((el) => getComputedStyle(el).backgroundColor)).toBe(
        "rgba(0, 0, 0, 0)",
      );
    }
    await dialog.getByRole("button", { name: /Version 1/ }).click();
    await expect(dialog.locator("h2")).toContainText("Version 1");
    await dialog.getByRole("link", { name: /Olivia/ }).click();
    await page.getByRole("button", { name: "Back to submission", exact: true }).click();
    await expect(dialog.locator("h2")).toContainText("Version 1");
    await page.keyboard.press("Escape");
    await expect(dialog).toHaveCount(0);
    await expect(page.getByLabel(copy.search)).toHaveValue("ATL");
    await expect(page.getByText("1 document", { exact: true })).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  });
test("return to the exact projects row from a supervisor and student", async ({ page }) => {
  await page.goto("/admin/projects?title=a&page=2");
  const link = page.locator("tbody tr").last().locator("a").last();
  await link.click();
  await page.getByRole("button", { name: "Back to projects", exact: true }).click();
  await expect(link).toBeFocused();
  await expect(page.getByText("Page 2 / 2")).toBeVisible();
  await page.getByText("Workshop Seat Planner").click();
  const member = page.locator('main a[href*="students?detail"]').first();
  await member.click();
  await page.getByRole("button", { name: "Back to project", exact: true }).click();
  await expect(member).toBeFocused();
  await page.getByText("All projects").click();
  await expect(page.getByLabel("Project title")).toHaveValue("a");
});
test("directory row supports browser back and forward", async ({ page }) => {
  await page.goto("/admin/students");
  const row = page.locator("tbody button").first();
  await row.click();
  await expect(page.locator(".operation-back")).toBeVisible();
  await page.goBack();
  await expect(row).toBeFocused();
  await page.goForward();
  await page.locator(".operation-back").click();
  await expect(row).toBeFocused();
});
test("audit tabs keep separate applied filters and clear independently", async ({ page }) => {
  await page.goto("/admin/audit-logs");
  await page.getByLabel("Outcome").selectOption("Failure");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await page.getByRole("tab", { name: "Activity logs" }).click();
  await page.getByLabel("Entity ID").fill("42");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await page.getByRole("tab", { name: "Security logs" }).click();
  await expect(page.getByLabel("Outcome")).toHaveValue("Failure");
  await page.getByRole("button", { name: "Clear filters" }).click();
  await expect(page.getByLabel("Outcome")).toHaveValue("");
  await page.getByRole("tab", { name: "Activity logs" }).click();
  await expect(page.getByLabel("Entity ID")).toHaveValue("42");
});
test("support is unique on sign-in and consistent in both color schemes", async ({ page }) => {
  for (const colorScheme of ["light", "dark"] as const) {
    await page.emulateMedia({ colorScheme });
    for (const route of ["/login", "/forgot-password", "/admin/dashboard"]) {
      await page.goto(route);
      const footer = page.getByRole("contentinfo");
      const links = footer.locator("button");
      await expect(links).toHaveCount(2);
      if (!route.startsWith("/admin"))
        await expect(page.locator("header .text-button")).toHaveCount(0);
      await expectReadable(links.first());
      await expectReadable(links.last());
      expect(
        await links.evaluateAll(
          (nodes) => new Set(nodes.map((n) => getComputedStyle(n).color)).size,
        ),
      ).toBe(1);
    }
  }
});
test("browser back after switching sidebar sections restores page and audit tab", async ({
  page,
}) => {
  await page.goto("/admin/students");
  await page.getByRole("button", { name: "Next", exact: true }).click();
  await expect(page.getByText(/Page 2 \/ /)).toBeVisible();
  await page.locator('aside a[href="/admin/audit-logs"]').click();
  await page.getByRole("tab", { name: "Activity logs" }).click();
  await page.getByLabel("Entity ID").fill("42");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await page.locator('aside a[href="/admin/projects"]').click();
  await expect(page.getByText("Campus Atlas")).toBeVisible();
  await page.goBack();
  await expect(page.getByLabel("Entity ID")).toHaveValue("42");
  await page.goBack();
  await expect(page.getByText(/Page 2 \/ /)).toBeVisible();
});
test("browser back closes inspector and restores trigger", async ({ page }) => {
  await page.goto("/admin/submissions");
  const button = page.locator(".file-grid button").first();
  await button.click();
  await expect(page.getByRole("dialog")).toBeVisible();
  await page.goBack();
  await expect(button).toBeFocused();
});
test("RTL queue targets and narrow screens", async ({ page }) => {
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto("/admin/submissions");
  await page.evaluate(() => {
    document.documentElement.dir = "rtl";
  });
  for (const width of [390, 768, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    await expect(page.locator(".file-grid")).toBeVisible();
    const targets = page.locator(".submission-monitor :is(button,select,input[type=search],a)");
    const small = await targets.evaluateAll((nodes) =>
      nodes
        .filter((n) => {
          const r = n.getBoundingClientRect();
          return r.width < 44 || r.height < 44;
        })
        .map((n) => n.textContent),
    );
    expect(small).toEqual([]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test("mouse return keeps row color without a double rectangle and Tab remains visible", async ({
  page,
}) => {
  for (const section of ["projects", "supervisors", "students", "assignments", "proposals"]) {
    await page.goto("/admin/" + section);
    const row = page.locator("tbody tr").first();
    const trigger = row.locator("th :is(a,button)").first();
    await trigger.click();
    await expect(
      page.locator(".operation-back, .admin-record .academic-heading a").first(),
    ).toBeVisible();
    await page.goBack();
    await expect(trigger).toBeFocused();
    await expect(trigger).toHaveCSS("outline-style", "none");
    await expect(row.locator("th")).toHaveCSS("outline-style", "none");
    await expect(row).toHaveCSS("background-color", "rgb(239, 244, 255)");
    await page.keyboard.press("Tab");
    await page.keyboard.press("Shift+Tab");
    await expect(trigger).toBeFocused();
    await expect(trigger).toHaveCSS("outline-style", "solid");
  }
});

test("a repeated upload needs no previous review and keeps its own filename", async ({ page }) => {
  const studentCalls: string[] = [];
  page.on("request", (request) => {
    if (request.url().includes("/api/Student/")) studentCalls.push(request.url());
  });
  await page.goto("/admin/submissions");
  await page.getByRole("button", { name: /Transit demand model/ }).click();
  const dialog = page.getByRole("dialog");
  await expect(dialog.locator(".version-option")).toHaveCount(2);
  await expect(dialog.locator(".version-option").first()).toContainText("Version 2 · Current");
  await expect(dialog).toContainText("demand-model-v2.pdf");
  await expect(dialog).not.toContainText("Team note");
  await expect(dialog.locator("dd").getByText("Submitted", { exact: true })).toBeVisible();
  await dialog.getByRole("button", { name: /Version 1/ }).click();
  await expect(dialog).toContainText("baseline-demand.pdf");
  await expect(dialog.locator("dd")).toContainText(["Awaiting review"]);
  await page.keyboard.press("Escape");
  await page.getByRole("button", { name: /Sensor calibration/ }).click();
  await expect(dialog).toContainText(copy.single);
  await expect(dialog).not.toContainText(copy.versions);
  await expect(dialog).toContainText("Changes requested");
  expect(studentCalls).toEqual([]);
});

test("late submissions show the deadline badge in the table and inspector", async ({ page }) => {
  await page.goto("/admin/submissions");
  for (const title of ["Atlas design brief", "Transit demand model"]) {
    const lateRow = page.locator(".file-grid tbody tr", { hasText: title });
    const lateBadge = lateRow.locator('[data-state="late"]');
    await expect(lateBadge).toHaveText(copy.late);
    await expectReadable(lateBadge);
  }
  await page.getByRole("button", { name: /Transit demand model/ }).click();
  const dialog = page.getByRole("dialog");
  await expect(dialog).toContainText(copy.deadline);
  await expect(dialog.locator('.deadline-value [data-state="late"]')).toHaveText(copy.late);
  await dialog.getByRole("button", { name: /Version 1/ }).click();
  await expect(dialog.locator('.deadline-value [data-state="late"]')).toHaveCount(0);
  await page.keyboard.press("Escape");
  const onTimeRow = page.locator(".file-grid tbody tr", { hasText: "Manuscript index" });
  await expect(onTimeRow.locator('[data-state="late"]')).toHaveCount(0);
});
