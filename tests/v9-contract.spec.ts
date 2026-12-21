import { test, expect, type Page } from "@playwright/test";
import type { AdminAssignedProjectListDto } from "../src/features/projects/types/projects.types";
import type { AdminProfileDto } from "../src/features/settings/types/settings.types";
const root = "https://capnexa.test/api/Admin/";
const profile: AdminProfileDto = {
  fullName: "Test Admin",
  email: "admin@example.edu",
  createdAt: "2026-03-01T00:00:00Z",
};
const supervisor = {
  supervisorId: 8,
  userId: "faculty-112",
  firstName: "Linda",
  lastName: "Ray",
  email: null,
  maxProjects: 4,
  assignedProjectsCount: 1,
  availableCapacity: 3,
};
const member = {
  userId: "student-473",
  firstName: "Lee",
  lastName: "Ali",
  fullName: "Lee Ali",
  isLeader: true,
  roleLabel: "Team lead",
};
const list: AdminAssignedProjectListDto = {
  items: [
    {
      projectId: 76,
      title: "Orbit",
      description: null,
      reviewedAt: null,
      supervisor,
      team: {
        teamId: 9,
        name: "Network",
        teamCode: "NT",
        memberCount: 1,
        maxMembers: 6,
        members: [member],
      },
    },
  ],
  page: 1,
  pageSize: 5,
  totalPages: 1,
  totalCount: 1,
};
async function login(page: Page) {
  await page.route("https://capnexa.test/api/**", (route) => {
    if (route.request().url().endsWith("/Auth/login"))
      return route.fulfill({
        json: {
          accessToken: "fixture",
          refreshToken: "fixture",
          tokenType: "Bearer",
          expiresInSeconds: 600,
          user: {
            id: "fixture",
            roles: ["Admin"],
            email: profile.email,
            firstName: "Test",
            lastName: "Admin",
          },
        },
      });
    return route.fulfill({
      json: { items: [], page: 1, pageSize: 5, totalPages: 0, totalCount: 0 },
    });
  });
  await page.goto("/login");
  await page.locator('input[name="email"]').fill("admin@example.edu");
  await page.locator('input[name="password"]').fill("fixture-password");
  await page.getByRole("button", { name: "Sign In", exact: true }).click();
  await expect(page.locator(".portal-sidebar")).toBeVisible();
}
test("assigned service states, filters, pagination, ID mapping and history", async ({ page }) => {
  await login(page);
  let mode = "malformed";
  await page.route(root + "AssignedProjects**", async (route) => {
    const req = route.request();
    expect(req.headers().authorization).toBe("Bearer fixture");
    const q = new URL(req.url()).searchParams;
    if (mode === "malformed")
      return route.fulfill({ json: { ...list, items: [{ ...list.items[0], supervisor: null }] } });
    if (mode === "denied") return route.fulfill({ status: 403, json: {} });
    if (mode === "expired") return route.fulfill({ status: 401, json: {} });
    expect(q.get("pageSize")).toBe("5");
    const items = [
      list.items[0],
      ...["Tide", "Dune", "Aurora", "Harbor", "Sky"].map((title, index) => ({
        ...list.items[0],
        title,
        projectId: 77 + index,
        supervisor: {
          ...supervisor,
          supervisorId: 20 + index,
          userId: "staff-" + index,
          firstName: "Tutor",
          lastName: String(index),
        },
        team: {
          ...list.items[0].team,
          teamId: 41 + index,
          name: "Team " + title,
          teamCode: "T" + index,
          members: [
            { ...member, userId: "reader-" + index, firstName: title, fullName: title + " Ali" },
          ],
        },
      })),
    ].filter(
      (item) =>
        item.team.teamCode.includes(q.get("teamCode") ?? "") &&
        item.title.includes(q.get("title") ?? ""),
    );
    const current = Number(q.get("page"));
    return route.fulfill({
      json: {
        ...list,
        page: current,
        items: items.slice((current - 1) * 5, current * 5),
        totalCount: items.length,
        totalPages: Math.ceil(items.length / 5),
      },
    });
  });
  await page.route(root + "Students/student-473/profile", (route) =>
    route.fulfill({
      json: {
        ...member,
        email: null,
        isActive: true,
        emailConfirmed: true,
        academicProfileComplete: true,
        department: null,
        academicYear: null,
        level: null,
        studentNumber: null,
        createdAt: profile.createdAt,
        teams: [],
      },
    }),
  );
  await page.route(root + "Supervisors/8", (route) =>
    route.fulfill({
      json: {
        ...supervisor,
        isActive: true,
        specialization: null,
        researchInterests: null,
        department: null,
        assignedProjects: [],
      },
    }),
  );
  await page.locator(".portal-sidebar").getByText("Projects", { exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("Could not load");
  mode = "denied";
  await page.getByText("Retry", { exact: true }).click();
  await expect(page.getByRole("alert")).toContainText("permission");
  mode = "ready";
  await page.getByText("Retry", { exact: true }).click();
  await expect(page.locator("tbody tr")).toHaveCount(5);
  await expect(page.locator(".academic-metrics dd")).toHaveText("6");
  await page.getByText("Next", { exact: true }).click();
  await expect(page.locator("tbody")).toContainText("Sky");
  await expect(page.locator("tbody tr")).toHaveCount(1);
  await page.getByRole("link", { name: "Sky", exact: true }).click();
  await expect(page).toHaveURL(/projects\/81\?page=2$/);
  await expect(page.getByRole("link", { name: "Sky Ali" })).toHaveAttribute(
    "href",
    "/admin/students?detail=reader-4",
  );
  await page.getByText("All projects", { exact: true }).click();
  await expect(page.getByText("Page 2 / 2")).toBeVisible();
  await page.getByText("Previous", { exact: true }).click();
  await page.getByText("Orbit", { exact: true }).click();
  await expect(page).toHaveURL(/projects\/76\?page=1$/);
  for (const name of ["Lee Ali", "Linda Ray"]) {
    await page.getByRole("link", { name }).click();
    await expect(page.locator("main h1")).toHaveText(name);
    await page.goBack();
    await expect(page.locator("main h1")).toHaveText("Orbit");
  }
  await page.goBack();
  await page.getByLabel("Project title").fill("Orbi");
  await page.getByLabel("Team code").fill("NT");
  await page.getByRole("button", { name: "Search", exact: true }).click();
  await expect(page.locator(".academic-metrics dd")).toHaveText("1");
  const request = page.waitForRequest(
    (req) =>
      req.url().includes("AssignedProjects?") &&
      req.url().includes("title=Orbi") &&
      req.url().includes("teamCode=NT"),
  );
  await page.getByRole("button", { name: "Refresh records" }).click();
  await request;
  await expect(page.locator("tbody tr")).toHaveCount(1);
  await page.getByLabel("Team code").fill("ZZ");
  await page.getByRole("button", { name: "Search", exact: true }).click();
  await expect(page.locator("main")).toContainText("No assigned projects");
  await expect(page.locator("main")).not.toContainText("Campus Atlas");
  mode = "expired";
  await page.getByText("Clear", { exact: true }).click();
  await expect(page).toHaveURL(/session-expired$/);
});
test("profile retry, save lock, email pending and password reauthentication", async ({ page }) => {
  await login(page);
  let unavailable = true,
    puts = 0,
    passwords = 0;
  let unlock = () => {};
  const lock = new Promise<void>((resolve) => {
    unlock = resolve;
  });
  await page.route(root + "Profile", async (route) => {
    const req = route.request();
    if (req.method() === "GET") {
      if (unavailable) return route.fulfill({ status: 503, json: { message: "Unavailable" } });
      return route.fulfill({ json: profile });
    }
    expect(req.method()).toBe("PUT");
    expect(req.postDataJSON()).toEqual({ firstName: "New", lastName: "Admin" });
    puts++;
    await lock;
    return route.fulfill({ json: { ...profile, fullName: "New Admin" } });
  });
  await page.route(root + "Profile/email-change", (route) => {
    expect(route.request().postDataJSON()).toEqual({
      currentPassword: "fixture",
      newEmail: "new@example.edu",
    });
    return route.fulfill({ json: { code: "email_change_confirmation_sent", message: "Sent" } });
  });
  await page.route(root + "Profile/password", (route) => {
    expect(route.request().postDataJSON()).toEqual({
      currentPassword: "fixture",
      newPassword: "NewDemo!42",
      confirmPassword: "NewDemo!42",
    });
    return ++passwords === 1
      ? route.fulfill({ status: 400, json: { message: "Wrong current password" } })
      : route.fulfill({ status: 204 });
  });
  await page.locator(".portal-topbar .portal-user").click();
  await expect(page.getByRole("alert")).toContainText("Unavailable");
  unavailable = false;
  await page.getByText("Retry", { exact: true }).click();
  await expect(page.getByLabel("Email address")).toHaveValue(profile.email ?? "");
  await page.getByLabel("First name").fill("New");
  await page.getByText("Save name", { exact: true }).click();
  await expect(page.getByText("Saving…")).toBeDisabled();
  await expect(page.locator(".portal-sidebar")).toContainText("Test Admin");
  unlock();
  await expect(page.locator(".portal-sidebar")).toContainText("New Admin");
  await expect(page.locator(".portal-topbar")).toContainText("New Admin");
  expect(puts).toBe(1);
  await page.getByLabel("Email address").fill("new@example.edu");
  await page.getByLabel("Current password").first().fill("fixture");
  await page.getByText("Send confirmation link").click();
  await expect(page.getByText(/Check your new inbox/)).toBeVisible();
  await expect(page.getByLabel("Email address")).toHaveValue("admin@example.edu");
  await page.getByLabel("Current password").last().fill("fixture");
  await page.getByLabel("New password", { exact: true }).fill("NewDemo!42");
  await page.getByLabel("Confirm new password").fill("NewDemo!42");
  const change = page.getByRole("button", { name: "Change password" });
  await change.click();
  await expect(page.getByRole("alert")).toHaveText("Wrong current password");
  await expect(page.getByLabel("Confirm new password")).toHaveValue("NewDemo!42");
  expect(await page.evaluate(() => JSON.stringify([localStorage, sessionStorage]))).not.toContain(
    "NewDemo!42",
  );
  await change.click();
  await expect(page).toHaveURL(/login$/);
  await expect(page.getByText(/Password changed/)).toBeVisible();
});
test("pending assigned list never shows preview, protected direct links require a session", async ({
  page,
}) => {
  for (const path of ["projects/76", "profile"]) {
    await page.goto("/admin/" + path);
    await expect(page).toHaveURL(/login$/);
  }
  await login(page);
  let release = () => {};
  const gate = new Promise<void>((resolve) => {
    release = resolve;
  });
  await page.route(root + "AssignedProjects**", async (route) => {
    await gate;
    await route.fulfill({ json: list });
  });
  await page.locator(".portal-sidebar").getByText("Projects", { exact: true }).click();
  await expect(page.getByText(/Loading assigned projects/)).toBeVisible();
  await expect(page.locator("main")).not.toContainText("Campus Atlas");
  release();
  await expect(page.locator("tbody")).toContainText("Orbit");
  await expect(page.locator("tbody tr")).toHaveCount(1);
  await expect(page.locator(".academic-metrics dd")).toHaveText("1");
  await expect(page.getByRole("button", { name: "Next" })).toBeDisabled();
});
