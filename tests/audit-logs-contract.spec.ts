import { expect, test, type Page, type Route } from "@playwright/test";
import type { AuthResponseDto } from "../src/features/auth/types/identity.types";
import type {
  AdminAuditLogActionsDto,
  AdminAuditLogItemDto,
  AuditListDto,
  SecurityAuditLogListItemDto,
} from "../src/features/audit-logs/types/audit-logs.types";

const origin = "https://capnexa.test";
const securityRoute = origin + "/api/Admin/SecurityAuditLogs";
const activityRoute = origin + "/api/Admin/AuditLogs";
const session: AuthResponseDto = {
  accessToken: "fixture-audit-bearer",
  tokenType: "Bearer",
  expiresInSeconds: 120,
  refreshToken: "fixture-refresh",
  user: {
    id: "admin-1",
    email: "audit@example.edu",
    firstName: "Audit",
    lastName: "Admin",
    roles: ["Admin"],
  },
};
const event: SecurityAuditLogListItemDto = {
  id: 17,
  createdAtUtc: "2026-11-29T18:28:12.1234567",
  eventType: "GitHubLoginFailed",
  outcome: "Failure",
  reasonCode: "remote_failure",
  provider: "GitHub",
  actorUserId: null,
  targetUserId: "user-17",
  maskedIdentifier: "a***@example.edu",
  ipAddress: "192.0.2.17",
  resourceType: null,
  resourceId: null,
};
const item: AdminAuditLogItemDto = {
  id: 71,
  action: "SupervisorReassigned",
  entityType: "Project",
  entityId: "42",
  userId: "admin-22",
  actorName: "Server Fixture Admin",
  description: "Project assigned to a different supervisor.",
  createdAt: "2026-11-29T15:02:00Z",
};
const actions: AdminAuditLogActionsDto = {
  actions: [{ action: "SupervisorReassigned", group: "Admin" }],
};

async function login(page: Page) {
  await page.route(origin + "/api/Identity/Auth/login", async (route) => {
    expect(route.request().method()).toBe("POST");
    await route.fulfill({ json: session });
  });
  await page.goto("/login");
  await page.locator('input[name="email"]').fill("audit@example.edu");
  await page.locator('input[name="password"]').fill("fixture-password");
  await page.getByRole("button", { name: "Sign In", exact: true }).click();
  await page.getByRole("link", { name: "Audit Logs", exact: true }).click();
}

function verifyRead(route: Route) {
  const request = route.request();
  expect(request.method()).toBe("GET");
  expect(request.headers().authorization).toBe("Bearer fixture-audit-bearer");
  expect(request.postData()).toBeNull();
  return new URL(request.url());
}

function listing<T>(
  items: T[],
  page = 1,
  pageSize = 20,
  totalCount = items.length,
): AuditListDto<T> {
  return { items, page, pageSize, totalCount, totalPages: Math.ceil(totalCount / pageSize) };
}

test("security uses the verified request, server counts, and list-projected details", async ({
  page,
}) => {
  const requests: URL[] = [];
  await page.route(securityRoute + "?*", async (route) => {
    const url = verifyRead(route);
    requests.push(url);
    const pageNumber = Number(url.searchParams.get("page"));
    const pageSize = Number(url.searchParams.get("pageSize"));
    const filtered = url.searchParams.has("outcome");
    const rows = [
      {
        ...event,
        id: pageNumber === 2 ? 16 : 17,
        userAgent: "must-not-display",
        accessToken: "must-not-display",
      },
    ];
    await route.fulfill({ json: listing(rows, pageNumber, pageSize, filtered ? 1 : 21) });
  });
  await login(page);
  await expect(page.getByText("21 records")).toBeVisible();
  await expect(page.getByText(/Demonstration data/)).toHaveCount(0);
  expect(Object.fromEntries(requests.at(-1)?.searchParams ?? [])).toEqual({
    page: "1",
    pageSize: "20",
  });
  await page.getByRole("button", { name: "Next" }).click();
  await expect(page.getByText("Page 2 of 2")).toBeVisible();
  expect(requests.at(-1)?.searchParams.get("page")).toBe("2");
  await page.getByLabel("User ID").fill(" user-17 ");
  await page.getByLabel("Event type").selectOption("GitHubLoginFailed");
  await page.getByLabel("Outcome").selectOption("Failure");
  await page.getByLabel("Provider").selectOption("GitHub");
  await page.getByLabel("From date (UTC)").fill("2026-11-29");
  await page.getByLabel("To date (UTC)").fill("2026-11-30");
  await page.getByLabel("Rows per page").selectOption("10");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect(page.getByText("1 record", { exact: true })).toBeVisible();
  expect(Object.fromEntries(requests.at(-1)?.searchParams ?? [])).toEqual({
    page: "1",
    pageSize: "10",
    userId: "user-17",
    eventType: "GitHubLoginFailed",
    outcome: "Failure",
    provider: "GitHub",
    from: "2026-11-29T00:00:00Z",
    to: "2026-11-30T23:59:59.9999999Z",
  });
  await expect(page.getByText(/18:28:12/)).toBeVisible();
  const count = requests.length;
  await page.getByRole("button", { name: /record 17$/ }).click();
  await expect(page.getByRole("dialog")).toContainText("192.0.2.17");
  await expect(page.getByRole("dialog")).toContainText("user-17");
  await expect(page.getByText("must-not-display")).toHaveCount(0);
  expect(requests).toHaveLength(count);
});

test("activity consumes its list, catalog, and detail on an activity-only server", async ({
  page,
}) => {
  await page.route(securityRoute + "?*", (route) => route.fulfill({ status: 404 }));
  const paths = new Set<string>();
  let listQuery = new URLSearchParams();
  await page.route(
    new RegExp("^https://capnexa\\.test/api/Admin/AuditLogs(?:[/?]|$)"),
    async (route) => {
      const url = verifyRead(route);
      paths.add(url.pathname);
      if (url.pathname.endsWith("/actions")) {
        expect(url.search).toBe("");
        return route.fulfill({ json: actions });
      }
      if (url.pathname.endsWith("/71")) {
        expect(url.search).toBe("");
        return route.fulfill({ json: item });
      }
      listQuery = url.searchParams;
      return route.fulfill({ json: listing([{ ...item, description: null }]) });
    },
  );
  await login(page);
  await expect(
    page.getByText("Security logs are unavailable on this server revision."),
  ).toBeVisible();
  await page.getByRole("tab", { name: "Activity logs" }).click();
  await expect(page.getByText("Server Fixture Admin")).toBeVisible();
  await page
    .getByRole("combobox", { name: "Action", exact: true })
    .selectOption("SupervisorReassigned");
  await page.getByLabel("Entity type").fill("Project");
  await page.getByLabel("Entity ID").fill("42");
  await page.getByLabel("User ID").fill("admin-22");
  await page.getByRole("button", { name: "Apply filters" }).click();
  await expect
    .poll(() => Object.fromEntries(listQuery))
    .toEqual({
      page: "1",
      pageSize: "20",
      action: "SupervisorReassigned",
      entityType: "Project",
      entityId: "42",
      userId: "admin-22",
    });
  await page.getByRole("button", { name: /record 71$/ }).click();
  await expect(page.getByRole("dialog")).toContainText(item.description ?? "");
  expect([...paths].sort()).toEqual([
    "/api/Admin/AuditLogs",
    "/api/Admin/AuditLogs/71",
    "/api/Admin/AuditLogs/actions",
  ]);
});

test("a security-only server shows unavailable activity without inserting preview records", async ({
  page,
}) => {
  await page.route(securityRoute + "?*", (route) => route.fulfill({ json: listing([event]) }));
  await page.route(activityRoute + "**", async (route) => {
    verifyRead(route);
    await route.fulfill({ status: 404 });
  });
  await login(page);
  await expect(page.getByText("1 record", { exact: true })).toBeVisible();
  await page.getByRole("tab", { name: "Activity logs" }).click();
  await expect(page.getByRole("alert")).toHaveText(
    "Activity logs are unavailable on this server revision.",
  );
  await expect(page.getByRole("table")).toHaveCount(0);
  await expect(page.getByText(/Demonstration data/)).toHaveCount(0);
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({ path: test.info().outputPath("activity-unavailable.png") });
  }
});

test("loading, invalid payload, retry, empty response, and forbidden use distinct states", async ({
  page,
}) => {
  let phase: "bad" | "empty" | "denied" = "bad";
  let releaseLoading: (() => void) | undefined;
  const loading = new Promise<void>((resolve) => {
    releaseLoading = resolve;
  });
  await page.route(securityRoute + "?*", async (route) => {
    verifyRead(route);
    if (phase === "bad") {
      await loading;
      await route.fulfill({ json: listing([{ ...event, id: "invalid-id" }]) });
    } else if (phase === "denied") {
      await route.fulfill({ status: 403, json: { message: "internal detail" } });
    } else {
      await route.fulfill({ json: listing([]) });
    }
  });
  await login(page);
  try {
    await expect(page.locator(".audit-records").getByRole("status")).toHaveText(
      "Loading audit records…",
    );
    if (process.env.CAPNEXA_SCREENSHOTS === "1") {
      await page.screenshot({ path: test.info().outputPath("security-loading.png") });
    }
  } finally {
    releaseLoading?.();
  }
  await expect(page.getByRole("alert")).toHaveText("Could not load audit data. Try again.");
  if (process.env.CAPNEXA_SCREENSHOTS === "1") {
    await page.screenshot({ path: test.info().outputPath("security-error.png") });
  }
  phase = "empty";
  await page.getByRole("button", { name: "Retry" }).click();
  await expect(page.getByText("No audit records have been recorded yet.")).toBeVisible();
  phase = "denied";
  await page.getByRole("button", { name: "Refresh" }).click();
  await expect(page.getByRole("alert")).toHaveText(
    "This account does not have permission to view these audit records.",
  );
  await expect(page.getByText("internal detail")).toHaveCount(0);
});

test("an unauthenticated route redirects before requesting audit data", async ({ page }) => {
  await page.route(origin + "/api/Admin/**", () => {
    throw new Error("Unauthenticated audit request");
  });
  await page.goto("/admin/audit-logs");
  await expect(page).toHaveURL(/\/login$/);
});
