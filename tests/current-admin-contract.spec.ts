import { expect, test, type Page } from "@playwright/test";
import type {
  AdminStudentListItemDto,
  StudentProfileDto,
} from "../src/features/students/types/students.types";
import type {
  AdminSupervisorDetailDto,
  AdminSupervisorListItemDto,
} from "../src/features/supervisors/types/supervisors.types";
import type {
  AdminProposalDetailDto,
  AdminProposalListItemDto,
  ProposalComparisonItemDto,
  ProposalComparisonPageDto,
} from "../src/features/proposals/types/proposals.types";
import type { AuthResponseDto } from "../src/features/auth/types/identity.types";

const origin = "https://capnexa.test";
const auth: AuthResponseDto = {
  accessToken: "fixture-admin",
  tokenType: "Bearer",
  expiresInSeconds: 120,
  refreshToken: "fixture-refresh",
  user: {
    id: "reviewer",
    email: "admin@example.edu",
    firstName: "Fixture",
    lastName: "Admin",
    roles: ["Admin"],
  },
};
const date = "2025-12-10T12:00:00Z";
const sampleStudent: AdminStudentListItemDto = {
  userId: "student-1",
  email: "alex@example.edu",
  firstName: "Alex",
  lastName: "Morgan",
  studentNumber: "STU-021",
  department: "Computer Science",
  academicYear: "2025–2026",
  academicProfileComplete: true,
  emailConfirmed: true,
  isActive: true,
  createdAt: date,
};
const sampleSupervisor: AdminSupervisorListItemDto = {
  supervisorId: 4,
  userId: "faculty-4",
  firstName: "Olivia",
  lastName: "Bennett",
  email: "olivia@example.edu",
  isActive: true,
  department: "Computer Science",
  specialization: "Distributed systems",
  researchInterests: "Accessible campus platforms",
  maxProjects: 3,
  assignedProjectsCount: 1,
  availableCapacity: 2,
};
const team = { teamId: 31, name: "Lens", teamCode: "TEAM-31", memberCount: 1 };
const proposal: AdminProposalListItemDto = {
  projectId: 31,
  title: "Library Lens",
  status: "PendingReview",
  submittedAt: date,
  reviewedAt: null,
  team,
  leaderName: "Priya Shah",
};
function listing<T>(items: T[]) {
  return { items, page: 1, pageSize: 20, totalCount: items.length, totalPages: 1 };
}
async function login(page: Page, session = auth) {
  await page.route(origin + "/api/Identity/Auth/login", async (route) => {
    expect(route.request().method()).toBe("POST");
    expect(route.request().postDataJSON()).toEqual({
      email: "admin@example.edu",
      password: "fixture-password",
    });
    await route.fulfill({ json: session });
  });
  await page.goto("/login");
  await page.locator('input[name="email"]').fill("admin@example.edu");
  await page.locator('input[name="password"]').fill("fixture-password");
  await page.getByRole("button", { name: "Sign In", exact: true }).click();
}

test("student details retry, cancel, deactivate, and reactivate with refreshed records", async ({
  page,
}) => {
  let active = true;
  let failDetails = true;
  const writes: boolean[] = [];
  await page.route(/^https:\/\/capnexa\.test\/api\/Admin\/Students(?:[/?]|$)/, async (route) => {
    const request = route.request();
    expect(request.headers().authorization).toBe("Bearer fixture-admin");
    const path = new URL(request.url()).pathname;
    if (path.endsWith("/profile")) {
      if (failDetails) {
        await route.fulfill({
          status: 503,
          json: { message: "Student records are temporarily unavailable." },
        });
        return;
      }
      const profile: StudentProfileDto = {
        ...sampleStudent,
        isActive: active,
        level: "Fourth year",
        teams: [
          {
            teamId: 26,
            name: "Atlas",
            teamCode: "TEAM-26",
            isLeader: true,
            isCreator: true,
            joinedAt: date,
            projects: [{ projectId: 26, title: "Campus Atlas", status: "Active", createdAt: date }],
          },
        ],
      };
      await route.fulfill({ json: profile });
    } else if (path.endsWith("/status")) {
      expect(request.method()).toBe("PUT");
      expect(request.postDataJSON()).toEqual({ isActive: !active });
      active = !active;
      writes.push(active);
      await route.fulfill({ json: { userId: sampleStudent.userId, isActive: active } });
    } else {
      const url = new URL(request.url());
      const filter = url.searchParams.get("isActive");
      const matchesFilter = filter === null || filter === String(active);
      await route.fulfill({
        json: listing(matchesFilter ? [{ ...sampleStudent, isActive: active }] : []),
      });
    }
  });

  await login(page);
  const student = page.getByRole("button", { name: "Alex Morgan", exact: true });
  await student.click();
  await expect(page.getByRole("alert")).toContainText("temporarily unavailable");
  failDetails = false;
  await page.getByRole("button", { name: "Retry" }).click();
  await expect(page.getByRole("main").getByText("Campus Atlas", { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Deactivate account" }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Cancel" }).click();
  await expect(page.getByRole("dialog")).toHaveCount(0);
  expect(writes).toEqual([]);
  await page.getByRole("button", { name: "Deactivate account" }).click();
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByText("Student account deactivated.")).toBeVisible();
  await expect(page.getByRole("cell", { name: "Inactive", exact: true })).toBeVisible();
  await page.getByLabel("Account status").selectOption("true");
  await expect(page.getByText("No matching records.")).toBeVisible();
  await page.getByRole("button", { name: "Clear filters" }).click();
  await student.click();
  await page.getByRole("button", { name: "Activate account" }).click();
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByText("Student account activated.")).toBeVisible();
  await expect(page.getByRole("cell", { name: "Active", exact: true })).toBeVisible();
  expect(writes).toEqual([false, true]);
  for (const width of [390, 768, 1440] as const) {
    await page.setViewportSize({ width, height: 900 });
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > window.innerWidth,
    );
    expect(overflow).toBe(false);
  }
});

test("supervisor capacity validates the assigned floor and refreshes after success", async ({
  page,
}) => {
  let capacity = sampleSupervisor.maxProjects;
  let updates = 0;
  await page.route(origin + "/api/Admin/Students?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(/^https:\/\/capnexa\.test\/api\/Admin\/Supervisors(?:[/?]|$)/, async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    expect(request.headers().authorization).toBe("Bearer fixture-admin");
    if (path.endsWith("/max-projects")) {
      expect(request.method()).toBe("PUT");
      expect(request.postDataJSON()).toEqual({ maxProjects: 4 });
      capacity = 4;
      updates++;
    }
    const item = { ...sampleSupervisor, maxProjects: capacity, availableCapacity: capacity - 1 };
    const detail: AdminSupervisorDetailDto = {
      ...item,
      assignedProjects: [
        {
          projectId: 26,
          title: "Campus Atlas",
          status: "Active",
          teamId: 26,
          teamName: "Atlas",
          teamCode: "TEAM-26",
        },
      ],
    };
    await route.fulfill({ json: path.endsWith("/Supervisors") ? listing([item]) : detail });
  });
  await login(page);
  await page.getByRole("link", { name: "Supervisors", exact: true }).click();
  await page.getByRole("button", { name: "Olivia Bennett", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Campus Atlas" })).toBeVisible();
  await page.getByRole("button", { name: "Maximum projects", exact: true }).click();
  const input = page.getByRole("spinbutton", { name: "Maximum projects" });
  await expect(input).toHaveValue("3");
  await input.fill("0");
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByRole("dialog")).toBeVisible();
  expect(updates).toBe(0);
  await input.fill("4");
  await page.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByText("Supervisor capacity updated.")).toBeVisible();
  await expect(page.getByRole("cell", { name: "1 / 4" })).toBeVisible();
  expect(updates).toBe(1);
});

test("proposal approval without notes navigates directly to assignments", async ({ page }) => {
  let approved = false;
  await page.route(origin + "/api/Admin/Students?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(origin + "/api/Admin/ProjectAssignments/unassigned?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(
    /^https:\/\/capnexa\.test\/api\/Admin\/ProjectProposals(?:[/?]|$)/,
    async (route) => {
      const request = route.request();
      const url = new URL(request.url());
      expect(request.headers().authorization).toBe("Bearer fixture-admin");
      if (url.pathname.endsWith("/review")) {
        expect(request.method()).toBe("PUT");
        expect(request.postDataJSON()).toEqual({ decision: "Approved", reason: null });
        approved = true;
      }
      const detail: AdminProposalDetailDto = {
        projectId: proposal.projectId,
        title: proposal.title,
        description: "Study-space availability",
        status: approved ? "Approved" : "PendingReview",
        createdAt: date,
        submittedAt: date,
        team: { ...team, maxMembers: 4, members: [] },
        review: approved
          ? {
              decision: "Approved",
              reason: null,
              reviewedByUserId: "reviewer",
              reviewedByName: "Fixture Admin",
              reviewedAt: date,
            }
          : null,
      };
      await route.fulfill({
        json: url.pathname.endsWith("/ProjectProposals")
          ? listing(approved ? [] : [proposal])
          : detail,
      });
    },
  );
  await login(page);
  await page.getByRole("link", { name: "Proposals", exact: true }).click();
  await page.getByRole("button", { name: "Library Lens" }).click();
  await expect(page.getByText("Study-space availability", { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Approve proposal" }).click();
  await expect(page.getByRole("dialog")).toContainText(
    "No archive search or comparison completed in this session.",
  );
  await page.getByRole("button", { name: "Confirm change" }).click();

  await expect(page).toHaveURL(/\/admin\/assignments$/);
  expect(approved).toBe(true);
});

test("Supervisor login cannot open Admin routes", async ({ page }) => {
  await login(page, { ...auth, user: { ...auth.user, roles: ["Supervisor"] } });
  await expect(page).toHaveURL(/\/supervisor\/profile$/);
  await page.evaluate(() => {
    history.pushState(null, "", "/admin/students");
    window.dispatchEvent(new PopStateEvent("popstate"));
  });
  await expect(page).toHaveURL(/\/forbidden$/);
});

test("manual proposal archive retries an unavailable endpoint and sends live query and evidence", async ({
  page,
}) => {
  const archiveRequests: URLSearchParams[] = [];
  let archiveAvailable = false;
  let attempts = 0;
  let finishApprovalAttempt: () => void = () => undefined;
  const approvalAttempt = new Promise<void>((resolve) => {
    finishApprovalAttempt = resolve;
  });
  let reviewed = false;
  await page.route(origin + "/api/Admin/ProjectAssignments/unassigned?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(origin + "/api/Admin/Students?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(
    /^https:\/\/capnexa\.test\/api\/Admin\/ProjectProposals(?:[/?]|$)/,
    async (route) => {
      const request = route.request();
      const url = new URL(request.url());
      expect(request.headers().authorization).toBe("Bearer fixture-admin");
      if (url.pathname.endsWith("/comparison-candidates")) {
        expect(request.method()).toBe("GET");
        archiveRequests.push(url.searchParams);
        if (!archiveAvailable) {
          await route.fulfill({ status: 503, json: { code: "archive_year_not_configured" } });
          return;
        }
        await route.fulfill({
          json: {
            items: [
              {
                projectId: 88,
                title: "Historic Study Finder",
                description: "Library seat reservation",
                status: "Approved",
                academicYear: "2024-2025",
              },
            ],
            page: 1,
            pageSize: 4,
            totalCount: 1,
            totalPages: 1,
            currentAcademicYearStart: 2026,
            historicalYearStarts: [2024],
          },
        });
        return;
      }
      if (url.pathname.endsWith("/review")) {
        expect(request.method()).toBe("PUT");
        expect(request.postDataJSON()).toEqual({
          decision: "Approved",
          reason: "This proposal reports availability without allowing reservations.",
        });
        attempts++;
        if (attempts === 1) {
          await approvalAttempt;
          return route.fulfill({ status: 500, json: { message: "Fixture failure" } });
        }
        reviewed = true;
      }
      const detail: AdminProposalDetailDto = {
        ...proposal,
        description: "Study-space availability",
        createdAt: date,
        status: reviewed ? "Approved" : "PendingReview",
        team: { ...team, maxMembers: 4, members: [] },
        review: null,
      };
      await route.fulfill({
        json: url.pathname.endsWith("/ProjectProposals")
          ? listing(reviewed ? [] : [proposal])
          : detail,
      });
    },
  );

  await login(page);
  await page.getByRole("link", { name: "Proposals", exact: true }).click();
  await page.getByRole("button", { name: "Library Lens" }).click();
  const archive = page.getByRole("region", { name: "Project archive" });
  await expect(archive.getByRole("alert")).toContainText("archive is unavailable");
  archiveAvailable = true;
  await archive.getByRole("button", { name: "Retry archive search" }).click();
  await expect(archive.getByText(/Historical projects are missing/)).toBeVisible();
  await archive.getByLabel("Archive academic year").selectOption("2024");
  await archive.getByLabel("Archive status").selectOption("Approved");
  await archive.getByLabel("Archive keywords").fill("library");
  await archive.getByRole("button", { name: "Search archive", exact: true }).click();
  await expect(
    archive.getByRole("button", { name: "Compare Historic Study Finder" }),
  ).toBeVisible();
  expect(Object.fromEntries(archiveRequests.at(-1) ?? [])).toEqual({
    search: "library",
    academicYearStart: "2024",
    status: "Approved",
    page: "1",
    pageSize: "4",
  });
  await archive.getByRole("button", { name: "Compare Historic Study Finder" }).click();
  await page.getByRole("button", { name: "Approve proposal" }).click();
  const dialog = page.getByRole("dialog");
  const note = dialog.getByLabel("Optional note");
  const confirm = dialog.getByRole("button", { name: "Confirm change" });
  await expect(dialog).toContainText("Archive search or comparison completed in this session.");
  await expect(dialog).toContainText("#88");
  await note.fill("This proposal reports availability without allowing reservations.");
  await confirm.click();
  await expect(confirm).toBeDisabled();
  await page.keyboard.press("Escape");
  await expect(dialog).toBeVisible();
  await expect(page).toHaveURL(/\/admin\/proposals$/);
  finishApprovalAttempt();
  await expect(dialog.getByRole("alert")).toContainText("could not be saved");
  await expect(note).toHaveValue(
    "This proposal reports availability without allowing reservations.",
  );
  await expect(page).toHaveURL(/\/admin\/proposals$/);
  expect(attempts).toBe(1);
  await confirm.click();
  await expect(page).toHaveURL(/\/admin\/assignments$/);
  expect(attempts).toBe(2);
  expect(reviewed).toBe(true);
});

test("academic filters send the configured exact values to both existing APIs", async ({
  page,
}) => {
  const students: URLSearchParams[] = [];
  const supervisors: URLSearchParams[] = [];
  await page.route(origin + "/api/Admin/Students?**", (route) => {
    const { searchParams } = new URL(route.request().url());
    students.push(searchParams);
    return route.fulfill({ json: { ...listing([sampleStudent]), totalPages: 2 } });
  });
  await page.route(origin + "/api/Admin/Supervisors?**", (route) => {
    const { searchParams } = new URL(route.request().url());
    supervisors.push(searchParams);
    return route.fulfill({ json: { ...listing([sampleSupervisor]), totalPages: 2 } });
  });
  await login(page);
  await page.getByRole("button", { name: "Next" }).click();
  await expect.poll(() => students.at(-1)?.get("page")).toBe("2");
  await page.getByLabel("Department", { exact: true }).selectOption("Information Systems");
  await page.getByLabel("Academic year", { exact: true }).selectOption("2026–2027");
  await page.getByRole("searchbox", { name: "Search records" }).fill("Morgan");
  await page.getByRole("button", { name: "Search records", exact: true }).click();
  await expect
    .poll(() => Object.fromEntries(students.at(-1) ?? []))
    .toMatchObject({
      page: "1",
      search: "Morgan",
      department: "Information Systems",
      academicYear: "2026–2027",
    });
  await page.getByRole("button", { name: "Clear filters" }).click();
  await expect.poll(() => students.at(-1)?.get("department")).toBe("");
  await expect.poll(() => students.at(-1)?.get("academicYear")).toBe("");
  await page.getByRole("link", { name: "Supervisors", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Supervisor directory" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Olivia Bennett" })).toBeVisible();
  await page.getByRole("button", { name: "Next" }).click();
  await expect.poll(() => supervisors.at(-1)?.get("page")).toBe("2");
  await page.getByLabel("Department", { exact: true }).selectOption("Information Systems");
  await page.getByLabel("Capacity", { exact: true }).selectOption("true");
  await expect
    .poll(() => Object.fromEntries(supervisors.at(-1) ?? []))
    .toMatchObject({
      page: "1",
      department: "Information Systems",
      hasCapacity: "true",
    });
});

// Fictional archive records used only by the contract-fixtures Playwright project.
const comparisonFixtures = {
  historical: {
    projectId: 88,
    title: "Fixture Historical Project",
    description: null,
    academicYear: "2024-2025",
    status: "Approved",
  },
  pending: {
    projectId: 105,
    title: "Fixture Current Proposal",
    description: null,
    academicYear: "2026-2027",
    status: "PendingReview",
  },
  approved: {
    projectId: 106,
    title: "Fixture Current Approved Project",
    description: null,
    academicYear: "2026-2027",
    status: "Approved",
  },
  otherCurrent: {
    projectId: 107,
    title: "Fixture Other Current Project",
    description: null,
    academicYear: "2026-2027",
    status: "Approved",
  },
  otherPending: {
    projectId: 108,
    title: "Fixture Other Current Proposal",
    description: null,
    academicYear: "2026-2027",
    status: "PendingReview",
  },
} satisfies Record<string, ProposalComparisonItemDto>;

async function openReferenceReview(page: Page) {
  await page.route(origin + "/api/Admin/Students?**", (route) =>
    route.fulfill({ json: listing([]) }),
  );
  await page.route(
    /^https:\/\/capnexa\.test\/api\/Admin\/ProjectProposals(?:[/?]|$)/,
    async (route) => {
      const request = route.request();
      const url = new URL(request.url());
      if (url.pathname.endsWith("/comparison-candidates")) {
        const pageNumber = Number(url.searchParams.get("page") ?? "1");
        const pageSize = Number(url.searchParams.get("pageSize") ?? "4");
        const year = url.searchParams.get("academicYearStart");
        const status = url.searchParams.get("status");
        const search = url.searchParams.get("search")?.toLowerCase() ?? "";
        const start = (pageNumber - 1) * pageSize;
        const items = Object.values(comparisonFixtures)
          .filter(
            (item) =>
              (!year || item.academicYear.startsWith(year)) &&
              (!status || item.status === status) &&
              item.title.toLowerCase().includes(search),
          )
          .sort(
            (left, right) =>
              right.academicYear.localeCompare(left.academicYear) ||
              left.projectId - right.projectId,
          );
        const response: ProposalComparisonPageDto = {
          items: items.slice(start, start + pageSize),
          currentAcademicYearStart: 2026,
          historicalYearStarts: [2024],
          page: pageNumber,
          pageSize,
          totalCount: items.length,
          totalPages: Math.ceil(items.length / pageSize),
        };
        return route.fulfill({ json: response });
      }
      if (url.pathname === "/api/Admin/ProjectProposals")
        return route.fulfill({ json: listing([proposal]) });

      const detail: AdminProposalDetailDto = {
        ...proposal,
        description: "Fixture proposal under review",
        createdAt: date,
        status: request.method() === "PUT" ? "Rejected" : "PendingReview",
        team: { ...team, maxMembers: 4, members: [] },
        review: null,
      };
      return route.fulfill({ json: detail });
    },
  );
  await login(page);
  await page.getByRole("link", { name: "Proposals", exact: true }).click();
  await page.getByRole("button", { name: proposal.title, exact: true }).click();
  const archive = page.getByRole("region", { name: "Project archive", exact: true });
  return {
    archive,
    compare: (item: ProposalComparisonItemDto) =>
      archive.getByRole("button", { name: `Compare ${item.title}`, exact: true }),
    decision: page.getByRole("region", { name: "Review decision", exact: true }),
    dialog: page.getByRole("dialog"),
  };
}

async function submitReferenceRejection(page: Page, notes: string) {
  await page.getByRole("button", { name: "Reject proposal", exact: true }).click();
  const dialog = page.getByRole("dialog");
  await dialog.getByRole("combobox", { name: "Rejection reason" }).selectOption("currentDuplicate");
  await dialog.getByLabel("Additional notes").fill(notes);
  const [request] = await Promise.all([
    page.waitForRequest(
      (request) =>
        request.method() === "PUT" &&
        new URL(request.url()).pathname ===
          `/api/Admin/ProjectProposals/${proposal.projectId}/review`,
    ),
    dialog.getByRole("button", { name: "Confirm change", exact: true }).click(),
  ]);
  await expect(dialog).toBeHidden();
  return request;
}

test("approval lists historical and current-year competing proposal references", async ({
  page,
}) => {
  const { archive, compare, decision, dialog } = await openReferenceReview(page);
  await compare(comparisonFixtures.pending).click();
  await archive.getByRole("button", { name: "Next" }).click();
  await compare(comparisonFixtures.historical).click();

  await expect(decision).toContainText("#105 · Fixture Current Proposal · 2026-2027");
  await expect(decision).toContainText("#88 · Fixture Historical Project · 2024-2025");
  await decision.getByRole("button", { name: "Approve proposal", exact: true }).click();
  await expect(dialog).toContainText("Similar archive projects · #105, #88");
});

test("rejection sends historical and competing proposal IDs in the existing review payload", async ({
  page,
}) => {
  const { archive, compare } = await openReferenceReview(page);
  await archive.getByRole("button", { name: "Next" }).click();
  await compare(comparisonFixtures.historical).click();
  await archive.getByRole("button", { name: "Previous" }).click();
  await compare(comparisonFixtures.pending).click();

  const notes = "The two projects have substantially overlapping objectives.";
  const request = await submitReferenceRejection(page, notes);
  expect(request.postDataJSON()).toEqual({
    decision: "Rejected",
    reason: `Rejection reason: Duplicate of another team's proposal this year. Similar archive projects: #88, #105. Additional notes: ${notes}`,
  });
});

test("current-year approved projects appear in both decision summaries", async ({ page }) => {
  const { compare, decision, dialog } = await openReferenceReview(page);
  await compare(comparisonFixtures.approved).click();
  await expect(decision).toContainText("#106 · Fixture Current Approved Project · 2026-2027");

  for (const action of ["Approve proposal", "Reject proposal"]) {
    await decision.getByRole("button", { name: action, exact: true }).click();
    await expect(dialog).toContainText("Similar archive projects · #106");
    await page.keyboard.press("Escape");
    await expect(dialog).toBeHidden();
  }
});

test("reference selection survives pagination and filtering, deduplicates and omits removed projects", async ({
  page,
}) => {
  const { archive, compare, decision } = await openReferenceReview(page);
  const { historical, pending, approved } = comparisonFixtures;
  await compare(pending).click();
  await compare(approved).click();
  await archive.getByRole("button", { name: "Next" }).click();
  await compare(historical).click();
  await expect(decision.locator(".proposal-decision-references span")).toHaveCount(3);

  await archive.getByRole("button", { name: "Previous" }).click();
  await expect(compare(pending)).toHaveAttribute("aria-pressed", "true");
  await archive.getByLabel("Archive status").selectOption("PendingReview");
  await expect(compare(approved)).toHaveCount(0);
  await expect(decision.locator(".proposal-decision-references span")).toHaveCount(3);
  await compare(pending).click();
  await expect(compare(pending)).toHaveAttribute("aria-pressed", "false");
  await compare(pending).click();
  await expect(decision.locator(".proposal-decision-references span")).toHaveCount(3);
  await archive.getByLabel("Archive academic year").selectOption("2024");
  await expect(archive.getByText(/No candidates matched this search/)).toBeVisible();
  await archive.getByLabel("Archive status").selectOption("");
  await expect(compare(historical)).toHaveAttribute("aria-pressed", "true");
  await archive.getByLabel("Archive keywords").fill("unmatched fixture title");
  await archive.getByRole("button", { name: "Search archive", exact: true }).click();
  await expect(archive.getByText(/No candidates matched this search/)).toBeVisible();
  await expect(decision.locator(".proposal-decision-references span")).toHaveCount(3);
  await page
    .getByRole("region", { name: "Manual comparison" })
    .getByRole("button", { name: `Remove ${pending.title}`, exact: true })
    .click();

  const request = await submitReferenceRejection(page, "");
  expect(request.postDataJSON()).toEqual({
    decision: "Rejected",
    reason:
      "Rejection reason: Duplicate of another team's proposal this year. Similar archive projects: #106, #88.",
  });
});
