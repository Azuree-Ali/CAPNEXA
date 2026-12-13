# Student Milestones API Plan

**Branch:** `Student-Work`  
**Scope:** Student-facing read APIs for the milestone timeline and milestone detail screens. This plan does not add Admin milestone-management endpoints or Flutter code.

**Status:** Backend endpoints, response DTOs, dashboard enrichment, and the EF migration are implemented. The Flutter client lives in the sibling project and was not modified here.

## Goal

Replace the milestone mock service in the Flutter app with authenticated Student API data. The API should support the project milestone timeline, the detail view for any milestone, and the dashboard's upcoming-deadline card.

## Flutter UI and mock-data findings

The Flutter app is in the sibling project `D:\.Net Course\CapNexaFlutter`. Relevant files:

- `lib/features/milestones/milestones_screen.dart` — timeline page.
- `lib/features/milestones/milestone_detail_screen.dart` — milestone detail page.
- `lib/features/milestones/widgets/milestone_card.dart` — timeline card display.
- `lib/features/home/home_screen.dart` and `lib/features/home/widgets/home_widgets.dart` — upcoming-deadline card on the student dashboard.
- `lib/services/mock/mock_milestone_service.dart` — current mock milestones and detail content.
- `lib/services/api/api_milestone_service.dart` and `lib/services/api/dashboard_mapper.dart` — current API-backed implementation and mapping behavior.

The milestone timeline displays:

- Overall progress percentage and final submission date.
- The student's position and total number of milestones.
- Ordered timeline cards showing date range, title, and status.
- For the active milestone, a progress bar, submission hint, and days remaining.
- A tap-through to the detail screen for the active milestone.

The detail screen displays:

- Milestone number and total, status, deadline, and days remaining.
- Per-milestone progress.
- Description (“About this milestone”), a list of submission requirements, and supervisor instructions.
- A link to previous feedback and an upload-submission action.

The dashboard displays the next deadline with its date, title, and days remaining, and links to the timeline/detail views.

The mock service contains six example milestones: Proposal and Analysis are completed; System Design is in progress at 70%; Implementation, Testing, and Final Report are upcoming. The mock plan says 62% overall and gives July 18, 2025 as final submission. Those numbers are mock values; the current backend's completed-count formula would calculate 33% for two completed out of six. The product needs one agreed progress formula before the API is implemented.

## Backend implementation and remaining gaps

The Student dashboard now returns the expanded milestone fields. The dedicated `GET /api/Student/Milestones` endpoint returns ordered timeline summaries and project progress; `GET /api/Student/Milestones/{milestoneId}` returns the full detail for any milestone in the student's approved project.

`Milestone` now persists start date, progress percentage, and supervisor instructions; requirements are stored as ordered `MilestoneRequirement` rows. The migration backfills existing completed milestones to 100% and all other existing statuses to 0%. Overall progress is the rounded average of milestone percentages. The Student endpoints are read-only and perform profile, active-account, team-membership, and approved-project checks.

The Flutter mapper in the sibling project still calls `/api/Student/Dashboard` for milestone plan/detail and currently leaves requirements/instructions empty. It needs to switch to the dedicated endpoints to display the new data. Admin write endpoints are outside this feature, so milestone details still need to be populated through seed data or another authorized source.

## Student API requests

Both endpoints require a Student bearer token, an active account, and a completed academic profile. The API must resolve the student's team and approved project server-side; the client must not supply a `projectId` to select another team's project.

### 1. List the current project's milestones

```http
GET /api/Student/Milestones
Authorization: Bearer <student-access-token>
```

No request body or query parameters. Return milestones in ascending `order`.

### 2. Get one milestone in the current project

```http
GET /api/Student/Milestones/{milestoneId}
Authorization: Bearer <student-access-token>
```

No request body. The API must verify that the milestone belongs to the student's current approved project. Return full detail for completed, active, and upcoming milestones, so the Flutter page can open any timeline item when desired.

## Response contracts

### Milestone list — `200 OK`

```json
{
  "projectId": 7,
  "projectTitle": "Campus Helper",
  "overallProgressPercentage": 45,
  "finalSubmissionDate": "2027-07-18T20:59:59Z",
  "completedCount": 2,
  "inProgressCount": 1,
  "milestones": [
    {
      "milestoneId": 1,
      "order": 1,
      "title": "Proposal",
      "startDate": "2027-05-01T00:00:00Z",
      "dueDate": "2027-05-12T20:59:59Z",
      "status": "Completed",
      "progressPercentage": 100,
      "daysRemaining": null
    },
    {
      "milestoneId": 3,
      "order": 3,
      "title": "System Design",
      "startDate": "2027-05-19T00:00:00Z",
      "dueDate": "2027-05-24T20:59:59Z",
      "status": "InProgress",
      "progressPercentage": 70,
      "daysRemaining": 4
    }
  ]
}
```

The example is abbreviated; the real `milestones` array contains every milestone. `finalSubmissionDate` is the latest non-null milestone due date. `daysRemaining` is null when there is no due date or the milestone is completed; for overdue milestones it may be `0` with an additional `isOverdue` flag if the UI needs to distinguish overdue from due today.

Implemented overall progress rule: average the persisted `progressPercentage` across all milestones and round to an integer. The migration maps completed milestones to 100% and other existing milestones to 0%; active milestone progress can be stored between 0% and 100% by a future authorized write workflow. The mock's 62% overall progress is not derived from its per-milestone values, so Flutter should display the API's calculated total.

### Milestone detail — `200 OK`

```json
{
  "milestoneId": 3,
  "projectId": 7,
  "order": 3,
  "totalMilestones": 6,
  "title": "System Design",
  "description": "Translate approved requirements into a complete technical blueprint covering architecture, data, interfaces, and interaction flows.",
  "startDate": "2027-05-19T00:00:00Z",
  "dueDate": "2027-05-24T20:59:59Z",
  "status": "InProgress",
  "progressPercentage": 70,
  "daysRemaining": 4,
  "requirements": [
    "System architecture diagram",
    "Database schema and data dictionary",
    "Interface wireframes",
    "API and validation specification"
  ],
  "supervisorInstructions": "Include validation rules in the architecture document. Use the department template for all diagrams."
}
```

The detail endpoint is read-only. Uploading a submission and reading submission/review history remain separate API features; this response only supplies the milestone detail screen content and its upload action context.

## Empty states and errors

- `200 OK` with `projectId: null`, `projectTitle: null`, zero progress, null final date, and an empty `milestones` list when the student has no approved project. This lets Flutter show its no-project state without treating it as a transport error.
- `401 Unauthorized` when the bearer token is missing or invalid.
- `403 Forbidden` with the existing `profile_completion_required` or `account_disabled` error codes when applicable.
- `404 Not Found` with `milestone_not_found` when the requested milestone is absent or does not belong to the student's approved project; do not reveal other teams' milestones.

Use the repository's existing business-error response shape: `{ "code": "...", "message": "..." }`.

## Implementation notes

1. The backend persists start date, progress percentage, requirements, and supervisor instructions; the migration backfills completed milestones to 100% and other existing milestones to 0%.
2. The Student list and detail endpoints verify profile completion, account activity, team membership, and approved-project ownership.
3. The Student dashboard now returns the full milestone display fields and computes overall progress as the rounded average of milestone percentages.
4. The Flutter API service and mapper still need to switch from dashboard-backed lookups to these dedicated endpoints. The Flutter source lives in the sibling project, outside this repository.
5. Admin milestone-management endpoints remain future work; until they exist, milestone data must be populated through seed data or another authorized data source.

## Not included in this feature

- Admin endpoints for creating or editing milestones.
- Student submission uploads, version history, supervisor reviews/grades, or feedback APIs.
- Notification generation or similarity analysis.

