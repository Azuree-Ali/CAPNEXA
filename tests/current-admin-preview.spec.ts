import { expect, test } from "@playwright/test";

test("student directory filters and paginates fictional records", async ({ page }) => {
  await page.goto("/admin/students");
  await expect(page.getByRole("heading", { name: "Student directory" })).toBeVisible();
  await page.getByRole("button", { name: "Next" }).click();
  await expect(page.getByText("Page 2 / 7")).toBeVisible();
  await page.getByLabel("Department", { exact: true }).selectOption("Computer Science");
  await page.getByLabel("Academic year", { exact: true }).selectOption("2025–2026");
  await expect(page.getByText("Page 2 / 7")).toHaveCount(0);
  await page.getByRole("searchbox", { name: "Search records" }).fill("Morgan");
  await page.getByRole("button", { name: "Search records", exact: true }).click();
  await expect(page.getByRole("button", { name: "Alex Morgan" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Maya Chen" })).toHaveCount(0);
  await page.getByRole("button", { name: "Clear filters" }).click();
  await expect(page.getByLabel("Department", { exact: true })).toHaveValue("");
  await expect(page.getByLabel("Academic year", { exact: true })).toHaveValue("");
  await expect(page.getByRole("option", { name: "All departments" })).toBeAttached();
  await expect(page.getByRole("option", { name: "All academic years" })).toBeAttached();
  await page.getByRole("button", { name: "Alex Morgan" }).click();
  await expect(page.getByRole("heading", { name: "Team memberships" })).toBeVisible();
  await page.getByRole("button", { name: "Deactivate account" }).click();
  await expect(page.getByRole("dialog")).toContainText("Demonstration data");
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(
    page
      .getByRole("row", { name: /Alex Morgan/ })
      .getByRole("cell", { name: "Inactive", exact: true }),
  ).toBeVisible();
});

test("supervisor capacity uses the assigned project count and excludes the current supervisor", async ({
  page,
}) => {
  await page.goto("/admin/supervisors");
  await page.getByRole("button", { name: "Olivia Bennett" }).click();
  await expect(page.getByRole("heading", { name: "Campus Atlas" })).toBeVisible();
  await page.getByRole("button", { name: "Maximum projects", exact: true }).click();
  await expect(page.getByRole("spinbutton", { name: "Maximum projects" })).toHaveAttribute(
    "min",
    "1",
  );
  await page.getByRole("spinbutton", { name: "Maximum projects" }).fill("4");
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByRole("cell", { name: "1 / 4" })).toBeVisible();
  await page.getByRole("button", { name: "Olivia Bennett" }).click();
  await page.getByRole("button", { name: "Reassign supervisor" }).click();
  await expect(page.getByLabel("Available supervisor")).toBeVisible();
  await expect(page.getByRole("option", { name: /Olivia Bennett/ })).toHaveCount(0);
});

test("approved fictional proposal enters the assignment queue and updates workload", async ({
  page,
}) => {
  await page.goto("/admin/proposals");
  await page.getByRole("button", { name: "Library Lens" }).click();
  await expect(page.getByRole("heading", { name: "Team members" })).toBeVisible();
  await page.getByRole("button", { name: "Approve proposal" }).click();
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page).toHaveURL(/\/admin\/assignments$/);
  await page.getByRole("button", { name: "Library Lens" }).click();
  await page.getByRole("button", { name: "Assign supervisor" }).click();
  await page.getByLabel("Available supervisor").selectOption("2");
  await expect(page.getByRole("dialog")).toContainText("3 / 4");
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByRole("button", { name: "Library Lens" })).toHaveCount(0);
  await page.getByRole("link", { name: "Supervisors", exact: true }).click();
  await page.getByRole("button", { name: "Daniel Reed" }).click();
  await expect(page.getByRole("heading", { name: "Library Lens" })).toBeVisible();
  await page.locator(".portal-sidebar").getByText("Projects", { exact: true }).click();
  await expect(page.locator(".academic-metrics dd")).toHaveText("11");
  await page.getByRole("link", { name: "Library Lens" }).click();
  await expect(page).toHaveURL(/projects\/2$/);
  await expect(page.locator("main")).toContainText("Daniel Reed");
  await page.getByRole("link", { name: "Nora Ibrahim" }).click();
  await expect(page.locator("main")).toContainText("Library Lens");
  await expect(page.locator("main")).toContainText("Approved");
  await page.getByRole("link", { name: "Overview", exact: true }).click();
  await expect(page.locator(".portal-sidebar .portal-count")).toHaveText([
    "33",
    "6",
    "11",
    "1",
    "2",
  ]);
  await expect(page.locator("[data-metric=projects] strong")).toHaveText("11");
  await expect(page.locator(".slot-summary")).toContainText("11 of 13 slots filled · 2 available");
  await expect(page.locator(".overview-queues")).not.toContainText("Library Lens");
});

for (const width of [390, 768, 1440]) {
  test(`four module directories fit the ${width}px viewport`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    for (const domain of ["students", "supervisors", "proposals", "assignments"]) {
      await page.goto(`/admin/${domain}`);
      await expect(page.getByRole("main").getByRole("table")).toBeVisible();
      expect(
        await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
      ).toBe(true);
      if (process.env.CAPNEXA_SCREENSHOTS === "1") {
        await page.screenshot({
          path: test.info().outputPath(`${domain}-${width}.png`),
          fullPage: true,
        });
      }
    }
  });
}

test("supervisor department selection resets pagination and combines with capacity", async ({
  page,
}) => {
  await page.goto("/admin/supervisors");
  await page.getByRole("button", { name: "Next" }).click();
  await expect(page.getByText("Page 2 / 2")).toBeVisible();
  const department = page.getByLabel("Department", { exact: true });
  await department.selectOption("Computer Science");
  await expect(page.getByText("Page 2 / 2")).toHaveCount(0);
  await page.getByLabel("Capacity", { exact: true }).selectOption("true");
  await expect(page.getByRole("button", { name: "Olivia Bennett" })).toBeVisible();
  await department.selectOption({ label: "All departments" });
  await expect(department).toHaveValue("");
  await expect(page.getByLabel("Capacity", { exact: true })).toHaveValue("true");
});
