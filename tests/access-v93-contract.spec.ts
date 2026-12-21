import { expect, test } from "@playwright/test";
import type { AuthResponseDto } from "../src/features/auth/types/identity.types";
test("only the identity response chooses the staff role and failed requests can be retried", async ({
  page,
}) => {
  const dto: AuthResponseDto = {
    accessToken: "test",
    tokenType: "Bearer",
    refreshToken: "test",
    expiresInSeconds: 90,
    user: {
      id: "example",
      email: "admin@example.edu",
      firstName: "Test",
      lastName: "User",
      roles: ["Student"],
    },
  };
  let attempt = 0;
  await page.route("https://capnexa.test/api/Identity/Auth/login", (route) => {
    expect(route.request().method()).toBe("POST");
    expect(route.request().postDataJSON()).toEqual({
      email: "admin@example.edu",
      password: "example",
    });
    attempt++;
    if (attempt === 1) return route.fulfill({ status: 401, json: { message: "Fixture detail" } });
    if (attempt === 2) return route.fulfill({ json: dto });
    return route.fulfill({ json: { ...dto, user: { ...dto.user, roles: ["Supervisor"] } } });
  });
  await page.goto("/login");
  await expect(page.locator(".staff-accounts")).toHaveCount(0);
  await expect(page.locator("body")).not.toContainText(/example.edu|Preview accounts/);
  await page.getByLabel("University email").fill("admin@example.edu");
  const password = page.locator('input[name="password"]');
  for (const error of ["Sign-in failed", "requires an administrator", null]) {
    await password.fill("example");
    await page.getByRole("button", { name: "Sign In", exact: true }).click();
    if (error) {
      await expect(page.getByRole("alert")).toContainText(error);
      await expect(password).toHaveValue("");
      await expect(page).toHaveURL(/login$/);
    }
  }
  await expect(page).toHaveURL(/supervisor\/profile$/);
  await expect(page.locator(".portal-sidebar")).not.toContainText("Submissions");
  expect(attempt).toBe(3);
});
