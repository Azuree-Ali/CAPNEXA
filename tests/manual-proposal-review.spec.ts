import { expect, test } from "@playwright/test";
import { expectReadable } from "./support/contrast";

test("manual review searches the four-year archive and saves a duplicate decision", async ({
  page,
}) => {
  await page.goto("/admin/proposals");
  await page.getByRole("button", { name: "Library Lens" }).click();
  const archive = page.getByRole("region", { name: "Project archive" });
  const decision = page.getByRole("region", { name: "Review decision" });
  const reject = decision.getByRole("button", { name: "Reject proposal" });

  await expect(
    archive.getByRole("button", { name: "Compare Library Lens", exact: true }),
  ).toHaveCount(0);
  await archive.getByRole("button", { name: "Next" }).click();
  await expect(archive).toContainText("Page 2 / 4");
  await archive.getByLabel("Archive academic year").selectOption("2023");
  await expect(archive.getByText("Campus Transport Planner")).toBeVisible();
  await expect(archive.getByRole("navigation")).toHaveCount(0);
  await expect(archive.getByRole("option", { name: "2022–2023" })).toHaveCount(0);

  await archive.getByLabel("Archive academic year").selectOption("");
  await archive.getByLabel("Archive keywords").fill("missing-topic");
  await archive.getByRole("button", { name: "Search archive", exact: true }).click();
  await expect(archive.getByText(/No candidates matched this search/)).toBeVisible();
  await archive.getByLabel("Archive keywords").fill("catalogue");
  await archive.getByRole("button", { name: "Search archive", exact: true }).click();
  const candidate = archive.getByRole("button", { name: "Compare Library Catalogue Explorer" });
  await candidate.click();
  await expect(candidate).toHaveAttribute("aria-pressed", "true");
  await expect(page.getByRole("region", { name: "Manual comparison" })).toContainText(
    "availability filters",
  );

  await expect(decision).toContainText("#101");
  await expect(decision.getByRole("checkbox")).toHaveCount(0);
  await expect(decision.getByRole("combobox")).toHaveCount(0);
  await reject.click();
  const dialog = page.getByRole("dialog");
  const reasons = dialog.getByLabel("Rejection reason");
  const note = dialog.getByLabel("Additional notes");
  const confirm = dialog.getByRole("button", { name: "Confirm change" });
  const labels = [
    "Duplicate of a project from the previous 3 academic years",
    "Duplicate of another team's proposal this year",
    "Unclear scope or weak technical objectives",
    "Not aligned with department capstone standards",
    "Insufficient technical complexity",
    "Other (specify below)",
  ];
  await expect(reasons.locator('option:not([value=""])')).toHaveText(labels);
  for (const label of labels.slice(0, 5)) {
    await reasons.selectOption({ label });
    await expect(confirm).toBeEnabled();
  }
  await reasons.selectOption({ label: labels[5] });
  await note.fill("   ");
  await expect(confirm).toBeDisabled();
  await expect(dialog.getByText(/Enter additional notes/)).toBeVisible();
  await reasons.selectOption({ label: labels[0] });
  await note.fill("x".repeat(2000));
  await expect(confirm).toBeDisabled();
  await expect(dialog.getByText(/2,000-character decision reason/)).toBeVisible();
  await note.fill("Both proposals cover catalogue search and availability.");
  await expect(dialog).toContainText("Similar archive projects · #101");
  await dialog.getByRole("button", { name: "Confirm change" }).click();
  await expect(page.getByText(/Proposal rejected/)).toBeVisible();
  await page.getByLabel("Status", { exact: true }).selectOption("Rejected");
  await page.getByRole("button", { name: "Library Lens" }).click();
  await expect(page.getByText(/Similar archive projects: #101/)).toContainText(
    "Additional notes: Both proposals cover catalogue search and availability.",
  );
});

for (const width of [390, 768, 1440]) {
  test(`proposal comparison fits ${width}px with visible focus and reduced motion`, async ({
    page,
  }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.emulateMedia({ reducedMotion: "reduce" });
    await page.goto("/admin/proposals");
    await page.getByRole("button", { name: "Library Lens" }).click();
    const archive = page.getByRole("region", { name: "Project archive" });
    for (const label of ["Archive keywords", "Archive academic year", "Archive status"]) {
      const control = archive.getByLabel(label);
      await expect(control).toBeEnabled();
      await page.keyboard.press("Tab");
      await control.focus();
      await expect(control).toHaveCSS("outline-offset", "-2px");
      await expect(control).toHaveCSS("outline-width", "2px");
      await expect(control.locator("..")).toHaveCSS("box-shadow", "none");
    }
    await archive.getByLabel("Archive keywords").fill("catalogue");
    await archive.getByLabel("Archive keywords").press("Enter");
    const compare = archive.getByRole("button", { name: "Compare Library Catalogue Explorer" });
    await compare.focus();
    await page.keyboard.press("Space");
    const comparison = page.getByRole("region", { name: "Manual comparison" });
    await expect(
      comparison.getByRole("heading", { name: "Library Catalogue Explorer" }),
    ).toBeVisible();
    await expect(compare).toHaveCSS("outline-style", "solid");
    await expectReadable(comparison.getByText(/availability filters/));
    await expectReadable(archive.getByText(/Search titles and descriptions/));
    const keywords = archive.getByLabel("Archive keywords");
    await keywords.fill("Research Archive");
    await keywords.press("Enter");
    await archive.getByRole("button", { name: "Compare Research Archive", exact: true }).click();
    await keywords.fill("Campus Atlas");
    await keywords.press("Enter");
    await archive.getByRole("button", { name: "Compare Campus Atlas", exact: true }).click();
    await keywords.fill("catalogue");
    await keywords.press("Enter");
    await expect(compare).toHaveAttribute("aria-pressed", "true");
    const decision = page.getByRole("region", { name: "Review decision" });
    await expect(decision).toContainText("#101 · Library Catalogue Explorer · 2025-2026");
    await expect(decision).toContainText("#5 · Research Archive · 2026-2027");
    await expectReadable(decision.getByText("#1 · Campus Atlas · 2026-2027", { exact: true }));

    for (const control of [
      compare,
      archive.getByLabel("Archive academic year"),
      page.getByRole("button", { name: "Approve proposal" }),
    ]) {
      const box = await control.boundingBox();
      expect(box?.width).toBeGreaterThanOrEqual(44);
      expect(box?.height).toBeGreaterThanOrEqual(44);
    }
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
    ).toBe(true);
    await page.getByRole("button", { name: "Approve proposal" }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog).toContainText("Archive search or comparison completed in this session.");
    await expect(dialog).toContainText("Similar archive projects · #101, #5, #1");
    await expect(dialog.locator(".proposal-modal-summary")).toHaveCSS("animation-name", "none");
    await expectReadable(
      dialog.getByText("Archive search or comparison completed in this session."),
    );
    expect(await dialog.evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(
      true,
    );
    if (process.env.CAPNEXA_SCREENSHOTS === "1" && width === 1440) {
      await page.screenshot({ path: test.info().outputPath("approve-1440.png") });
    }
    await page.keyboard.press("Escape");
    await expect(dialog).not.toBeVisible();
    await expect(page.getByRole("button", { name: "Approve proposal" })).toBeFocused();
    await page.getByRole("button", { name: "Reject proposal" }).click();
    await dialog
      .getByRole("combobox", { name: "Rejection reason", exact: true })
      .selectOption("historicalDuplicate");
    expect(await dialog.evaluate((element) => element.scrollWidth <= element.clientWidth)).toBe(
      true,
    );
    if (process.env.CAPNEXA_SCREENSHOTS === "1" && width === 1440) {
      await page.screenshot({ path: test.info().outputPath("reject-1440.png") });
    }
    await page.keyboard.press("Escape");
    await expect(dialog).not.toBeVisible();
    if (process.env.CAPNEXA_SCREENSHOTS === "1") {
      await page.evaluate(() => window.scrollTo(0, 0));
      await page.screenshot({
        path: test.info().outputPath(`proposal-review-${width}.png`),
        fullPage: true,
      });
    }
    await page.evaluate(() => {
      document.documentElement.dir = "rtl";
    });
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
    ).toBe(true);
  });
}
