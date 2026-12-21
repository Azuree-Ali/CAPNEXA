import { expect, test } from "@playwright/test";

test("submission inspector opens the corresponding review history", async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 900 });
  await page.goto("/admin/submissions");
  await page.getByLabel("Review status").selectOption("Awaiting review");
  await expect(page.getByText("Atlas route mapping outline")).toHaveCount(0);
  await page.getByText("Atlas design brief", { exact: true }).click();
  await page.getByRole("link", { name: "Review history" }).click();
  await expect(page.getByRole("heading", { name: "v1 · Initial design brief" })).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(390);
});

test("assistant links an answer to evidence and handles missing evidence", async ({ page }) => {
  await page.goto("/admin/assistant");
  await page.getByRole("button", { name: "Who supervises Campus Atlas?" }).click();
  await expect(page.getByRole("link", { name: "Atlas project" })).toBeVisible();
  await page.getByLabel("Academic question").fill("What is the defense venue?");
  await page.getByRole("button", { name: "Find answer" }).click();
  await expect(page.getByText("No verified answer is available for this query.")).toBeVisible();
  await expect(page.getByRole("link", { name: "Atlas project" })).toHaveCount(0);
});

test("compares selected supervisors and filters unread notifications", async ({ page }) => {
  await page.goto("/admin/recommendations");
  await page.getByRole("checkbox", { name: /Olivia Bennett/ }).check();
  await page.getByRole("checkbox", { name: /Sam Reed/ }).check();
  await page.getByRole("link", { name: "Compare selected candidates" }).click();
  await expect(page.getByRole("columnheader", { name: "Dr. Sam Reed" })).toBeVisible();
  await page.goto("/admin/notifications?view=unread");
  const mark = page.getByRole("button", { name: "Mark as read" });
  await mark.first().click();
  await mark.first().click();
  await expect(page.getByText("You have no unread updates.")).toBeVisible();
});
