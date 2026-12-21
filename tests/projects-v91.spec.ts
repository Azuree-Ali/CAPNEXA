import { test, expect } from "@playwright/test";
import { operationsPreview as seed } from "../src/features/dashboard/content/operationsPreview.content";

test("shared records reconcile students, roles, eligibility and capacity", () => {
  const { proposals, students, supervisors } = seed;
  const assigned = supervisors.flatMap((s) => s.assignedProjects.map((p) => p.projectId));
  expect(new Set(assigned).size).toBe(10);
  expect(assigned).toHaveLength(10);
  expect(new Set(students.map((s) => s.userId)).size).toBe(students.length);
  expect(new Set(proposals.map((p) => p.projectId)).size).toBe(proposals.length);
  expect(new Set(proposals.map((p) => p.team.teamCode)).size).toBe(proposals.length);
  for (const s of supervisors) {
    expect(s.assignedProjectsCount).toBe(s.assignedProjects.length);
    expect(s.availableCapacity).toBe(s.maxProjects - s.assignedProjectsCount);
    expect(s.availableCapacity).toBeGreaterThanOrEqual(0);
    for (const p of s.assignedProjects) {
      expect(proposals.find((q) => q.projectId === p.projectId)).toMatchObject({
        title: p.title,
        status: "Approved",
        team: { name: p.teamName, teamId: p.teamId, teamCode: p.teamCode },
      });
    }
  }
  for (const p of proposals) {
    expect(p.team.members.filter((m) => m.isLeader)).toHaveLength(1);
    expect(p.team.members).toHaveLength(p.team.memberCount);
    if (assigned.includes(p.projectId)) {
      expect(p.description).toBeTruthy();
      expect(Date.parse(p.review?.reviewedAt ?? "")).toBeGreaterThanOrEqual(
        Date.parse(p.createdAt),
      );
    }
    for (const m of p.team.members) {
      const student = students.find((s) => s.userId === m.userId);
      expect(student).toMatchObject({
        firstName: m.firstName,
        lastName: m.lastName,
        teams: [
          {
            teamId: p.team.teamId,
            teamCode: p.team.teamCode,
            isLeader: m.isLeader,
            projects: [{ title: p.title, status: p.status, projectId: p.projectId }],
          },
        ],
      });
    }
  }
  expect(
    proposals.filter((p) => !assigned.includes(p.projectId)).map((p) => [p.title, p.status]),
  ).toEqual([
    ["Library Lens", "PendingReview"],
    ["Campus Maps", "Approved"],
    ["Lab Inventory", "Rejected"],
    ["Research Archive", "PendingReview"],
    ["Studio Scheduler", "Approved"],
  ]);
});

test("two pages, title and code search, reset, refresh, back and direct links", async ({
  page,
}) => {
  await page.goto("/admin/projects");
  const main = page.locator("main");
  const count = main.locator(".academic-metrics dd");
  const search = page.getByRole("button", { name: "Search", exact: true });
  const title = page.getByLabel("Project title"),
    code = page.getByLabel("Team code");
  await expect(main.locator("h1")).toHaveText("Project directory");
  await expect(count).toHaveText("10");
  await expect(page.getByRole("button", { name: "Previous" })).toBeDisabled();
  await page.getByRole("button", { name: "Next" }).click();
  await expect(main.getByText("Page 2 / 2")).toBeVisible();
  await expect(main.locator("tbody tr")).toHaveCount(5);
  await expect(main.getByText("Food Rescue Network")).toBeVisible();
  await title.fill("a");
  await search.click();
  await expect(count).toHaveText("9");
  await page.getByRole("button", { name: "Next" }).click();
  await expect(main.getByText("Page 2 / 2")).toBeVisible();
  await expect(main.locator("tbody tr")).toHaveCount(4);
  await expect(page.getByRole("button", { name: "Next" })).toBeDisabled();
  await main.getByText("Workshop Seat Planner").click();
  await expect(page).toHaveURL(/projects\/14\?title=a&page=2$/);
  await main.getByText("All projects").click();
  await expect(title).toHaveValue("a");
  await expect(main.getByText("Page 2 / 2")).toBeVisible();
  await page.getByRole("button", { name: "Refresh records" }).click();
  await expect(main.getByText("Workshop Seat Planner")).toBeVisible();
  await title.fill(" search ");
  await search.click();
  await expect(count).toHaveText("2");
  await code.fill("ec");
  await search.click();
  await expect(count).toHaveText("1");
  await expect(main.locator("tbody")).toContainText("Lecture Search");
  await page.getByRole("button", { name: "Clear", exact: true }).click();
  await expect(title).toHaveValue("");
  await expect(code).toHaveValue("");
  await expect(count).toHaveText("10");
  await page.goto("/admin/projects/15");
  await expect(main.locator("h1")).toHaveText("Food Rescue Network");
});

test("all ten projects open the same student and supervisor records as the directories", async ({
  page,
}) => {
  test.setTimeout(120000);
  const main = page.locator("main");
  await page.goto("/admin/projects");
  const ids = new Set<number>();
  for (let n = 1; n <= 2; n++) {
    await expect(main.getByText("Page " + n + " / 2")).toBeVisible();
    const titles = await main.locator("tbody th a").allTextContents();
    expect(titles).toHaveLength(5);
    for (const title of titles) {
      const p = seed.proposals.find((q) => q.title === title);
      if (!p) throw new Error(title);
      const supervisor = seed.supervisors.find((s) =>
        s.assignedProjects.some((q) => q.projectId === p.projectId),
      );
      if (!supervisor) throw new Error(title);
      expect(p.status).toBe("Approved");
      ids.add(p.projectId);
      await main.getByRole("link", { name: title, exact: true }).click();
      await expect(main.locator("h1")).toHaveText(title);
      await expect(main).toContainText(p.team.teamCode);
      for (const m of p.team.members) {
        const name = m.firstName + " " + m.lastName;
        const link = main.getByRole("link", { name });
        await expect(link).toHaveAttribute("href", "/admin/students?detail=" + m.userId);
        await link.click();
        await expect(main.locator("h1")).toHaveText(name);
        await expect(main).toContainText(p.team.teamCode);
        await expect(main).toContainText(title);
        await page.goBack();
      }
      const name = supervisor.firstName + " " + supervisor.lastName;
      const link = main.getByRole("link", { name });
      await expect(link).toHaveAttribute(
        "href",
        "/admin/supervisors?detail=" + supervisor.supervisorId,
      );
      await link.click();
      await expect(main.locator("h1")).toHaveText(name);
      await expect(main.getByRole("heading", { name: title, exact: true })).toBeVisible();
      await page.goBack();
      await main.getByText("All projects").click();
      await expect(main.getByText("Page " + n + " / 2")).toBeVisible();
    }
    if (n === 1) await main.getByText("Next", { exact: true }).click();
  }
  expect(ids.size).toBe(10);
});
