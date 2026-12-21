import { expect, test } from "@playwright/test";
import type { AuthResponseDto } from "../src/features/auth/types/identity.types";
import type { AdminProposalListDto } from "../src/features/proposals/types/proposals.types";
import type { AdminUnassignedProjectListDto } from "../src/features/assignments/types/assignments.types";
import { expectReadable } from "./support/contrast";

test("overview reads both queue totals, distinguishes empty and failed, and retries independently", async ({
  page,
}) => {
  const origin = "https://capnexa.test";
  const auth: AuthResponseDto = {
    accessToken: "fixture-admin",
    tokenType: "Bearer",
    expiresInSeconds: 120,
    refreshToken: "fixture-refresh",
    user: {
      id: "admin-fixture",
      email: "admin@example.edu",
      firstName: "Fixture",
      lastName: "Admin",
      roles: ["Admin"],
    },
  };
  const proposals: AdminProposalListDto = {
    items: [
      {
        projectId: 1,
        title: "A queue record",
        team: { teamId: 1, name: "Capstone team", teamCode: "CAP-1", memberCount: 3 },
        leaderName: "Fixture Lead",
        reviewedAt: null,
        submittedAt: null,
        status: "PendingReview",
      },
    ],
    page: 1,
    pageSize: 20,
    totalCount: 27,
    totalPages: 2,
  };
  const assignments: AdminUnassignedProjectListDto = {
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
    totalPages: 0,
  };
  await page.route(origin + "/api/Identity/Auth/login", (route) => route.fulfill({ json: auth }));
  await page.route(origin + "/api/Admin/Students?*", (route) =>
    route.fulfill({ json: { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 } }),
  );

  await page.route(origin + "/api/Admin/Supervisors?*", (route) =>
    route.fulfill({ json: { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 } }),
  );
  let projectsFailed = true;
  await page.route(origin + "/api/Admin/AssignedProjects?*", (route) => {
    expect(new URL(route.request().url()).searchParams.get("pageSize")).toBe("1");
    return projectsFailed
      ? route.fulfill({ status: 503, json: {} })
      : route.fulfill({ json: { items: [], page: 1, pageSize: 1, totalCount: 0, totalPages: 0 } });
  });
  let proposalsRead = 0;
  let assignmentsRead = 0;
  const releaseProposals = Promise.withResolvers<void>();
  await page.route(origin + "/api/Admin/ProjectProposals?*", async (route) => {
    const request = route.request();
    if (request.failure()) return;
    expect(request.method()).toBe("GET");
    expect(request.headers().authorization).toBe("Bearer fixture-admin");
    expect(Object.fromEntries(new URL(request.url()).searchParams)).toEqual({
      page: "1",
      status: "PendingReview",
    });
    proposalsRead++;
    await releaseProposals.promise;
    await route.fulfill({ json: proposals });
  });
  let shouldFail = true;
  await page.route(origin + "/api/Admin/ProjectAssignments/unassigned?*", async (route) => {
    const request = route.request();
    if (request.failure()) return;
    expect(request.method()).toBe("GET");
    expect(request.headers().authorization).toBe("Bearer fixture-admin");
    expect(Object.fromEntries(new URL(request.url()).searchParams)).toEqual({
      page: "1",
    });
    assignmentsRead++;
    if (shouldFail) await route.fulfill({ status: 503, json: { message: "Unavailable" } });
    else await route.fulfill({ json: assignments });
  });

  await page.goto("/login");
  await page.locator('input[name="email"]').fill("admin@example.edu");
  await page.locator('input[name="password"]').fill("fixture-password");
  await page.getByRole("button", { name: "Sign In", exact: true }).click();
  await page.getByRole("link", { name: "Overview", exact: true }).click();
  try {
    await expect(page.getByText("Loading queue…", { exact: true }).first()).toBeVisible();
    await expect(page.getByText("Queue count unavailable", { exact: true })).toBeVisible();
  } finally {
    releaseProposals.resolve();
  }
  await expect(page.getByText("27 proposals awaiting review", { exact: true })).toBeVisible();
  await expectReadable(page.getByText("Queue count unavailable", { exact: true }));
  await expect(page.getByRole("region", { name: "Cohort snapshot" })).toBeVisible();
  await expect(page.getByRole("heading", { name: "Project health status" })).toHaveCount(0);
  await expect(page.getByRole("button", { name: "Export preview" })).toHaveCount(0);

  await expect(page.locator("[data-metric=projects]")).toContainText("Count unavailable");
  await expect(page.locator(".portal-sidebar a[href='/admin/projects'] .portal-count")).toHaveCount(
    0,
  );
  projectsFailed = false;
  await page.getByRole("button", { name: "Retry Projects" }).click();
  await expect(page.locator(".dashboard-metrics strong")).toHaveText(["0", "0", "0"]);
  await expect(page.locator(".portal-sidebar .portal-count")).toHaveText(["0", "0", "0", "27"]);
  await expect(page.locator("main")).not.toContainText(/Campus Atlas|Olivia Bennett|Library Lens/);
  const firstProposalReads = proposalsRead;
  const firstAssignmentReads = assignmentsRead;
  shouldFail = false;
  const retry = page.getByRole("button", { name: "Retry Supervisor assignment" });
  await expect(retry).toHaveCSS("min-block-size", "44px");
  await expectReadable(retry);
  await retry.click();
  await expect(
    page.getByText("No approved projects awaiting assignment", { exact: true }),
  ).toBeVisible();
  await expect(page.getByText("27 proposals awaiting review", { exact: true })).toBeVisible();
  await expect(page.locator(".portal-sidebar .portal-count")).toHaveText([
    "0",
    "0",
    "0",
    "27",
    "0",
  ]);
  expect(proposalsRead).toBe(firstProposalReads);
  expect(assignmentsRead).toBe(firstAssignmentReads + 1);
  await expect(page.getByRole("link", { name: "View audit logs" })).toHaveAttribute(
    "href",
    "/admin/audit-logs",
  );
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({
      path: test.info().outputPath("overview-live-fixtures.png"),
      animations: "disabled",
    });
  }
});
