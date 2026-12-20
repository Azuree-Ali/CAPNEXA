# CAPNEXA Backend API and Flutter Integration Guide

This guide describes the backend API as it exists in the original `CAPNEXAAPI` project and the intended Flutter flow. It separates implemented endpoints from planned features so the Flutter app does not depend on routes that do not exist yet.

## 1. API basics

- Local API origin: `https://localhost:7072` (verify the active launch profile and `AppUrls:ApiBaseUrl`).
- Android emulator: use the host machine address reachable from the emulator, commonly `https://10.0.2.2:7072`; the API must be reachable and the development TLS certificate trusted.
- Send JSON with `Content-Type: application/json` and `Accept: application/json`.
- Protected requests use `Authorization: Bearer <accessToken>`.
- ASP.NET Core routes are case-insensitive. Paths below show their controller route shape.
- Authentication endpoints are under `/api/Identity/Auth`, because the controller's area is `Identity`.
- The backend uses SQL Server and EF Core. Identity and academic data are persisted there. OAuth returns the normal auth response directly to the configured Flutter callback fragment; there is no exchange-code endpoint.

## 2. Flutter sign-in and onboarding flow

### Email and password registration

1. Flutter collects first name, last name, email, student number, department, academic year, password, and password confirmation.
2. Flutter calls `POST /api/Identity/Auth/register`.
3. Backend creates the Identity user, Student role, and academic profile, then sends an email-confirmation link.
4. Flutter shows the confirmation instruction. Registration does not return tokens, so do not route to authenticated screens yet.
5. User opens the email link. The API confirms the address and redirects to the frontend login page with `confirmed=true` or `false`.
6. After confirmation, Flutter calls login, securely stores both tokens, then calls `GET /api/Student/Profile`.
7. Since regular registration already includes the required academic data, `academicProfileComplete` should be true. Do not send the student through completion again.

### Google or GitHub sign-in

1. Flutter opens the provider login URL in a system browser or OAuth-capable authentication session; it is a redirect flow, not a JSON Dio call.
2. Provider returns to the API callback. The backend creates or finds the user, assigns the Student role for new external accounts, and issues the normal auth response.
3. API redirects to the configured Flutter callback with `#auth=<base64url-json>`; Flutter decodes it and securely stores `accessToken` and `refreshToken`.
4. Flutter calls `GET /api/Student/Profile`. If `academicProfileComplete` is false, display the academic onboarding form.
5. Submit `studentNumber`, `department`, `academicYear`, and optional `level` to `POST /api/Student/Profile/complete`.
6. Backend returns the updated profile. Flutter can continue to the student app using that response.

Required completion fields are exactly student number, department, and academic year. `Level` is optional. An incomplete student can retrieve and complete their own profile and use the account-maintenance actions in the Profile controller. The profile response is the source of truth for the onboarding decision.

## 3. Current implemented endpoints

### Identity and authentication

| Method | Route | Authentication | Result |
|---|---|---|---|
| POST | `/api/Identity/Auth/register` | Public | Creates password account and academic profile; sends confirmation email |
| POST | `/api/Identity/Auth/resend-confirmation` | Public | Resends the email confirmation link without disclosing whether an account exists |
| GET | `/api/Identity/Auth/confirm-email?userId=...&token=...` | Public/browser | Confirms email and redirects to frontend login |
| POST | `/api/Identity/Auth/login` | Public | Returns access token, refresh token, and user |
| POST | `/api/Identity/Auth/refresh` | Public | Rotates refresh token and returns new auth response |
| GET | `/api/Identity/Auth/google/login` | Public/browser | Starts Google OAuth |
| GET | `/api/Identity/Auth/github/login` | Public/browser | Starts GitHub OAuth |

### Student profile

All protected routes require a valid bearer token and Student role, except the email-change confirmation routes, which are public browser/form endpoints.

| Method | Route | Authentication | Result |
|---|---|---|---|
| GET | `/api/Student/Profile` | Student bearer | Returns own profile and academic completion state |
| PUT | `/api/Student/Profile` | Student bearer | Updates first and last name |
| POST | `/api/Student/Profile/password` | Student bearer | Changes password or adds one to confirmed external account |
| POST | `/api/Student/Profile/complete` | Student bearer | Creates academic profile for external account |
| POST | `/api/Student/Profile/email-change` | Student bearer | Sends confirmation link to new email |
| GET | `/api/Student/Profile/confirm-email-change?userId=...&newEmail=...&token=...` | Public/browser | Displays confirmation form |
| POST | `/api/Student/Profile/confirm-email-change` | Public form | Confirms email change; expects form URL encoding |
| POST | `/api/Student/Teams` | Student bearer | Create team; creator is leader |
| GET | `/api/Student/Teams/me` | Student bearer | Read own team and members |
| POST | `/api/Student/Teams/join` | Student bearer | Join by invite code |
| POST | `/api/Student/Teams/leave` | Student bearer | Leave team as a non-leader |
| GET | `/api/Student/ProjectProposals` | Student bearer | List proposal attempts for own team |
| POST | `/api/Student/ProjectProposals` | Student bearer, team leader | Create a draft proposal |
| PUT | `/api/Student/ProjectProposals/{projectId}` | Student bearer, team leader | Edit a draft proposal |
| POST | `/api/Student/ProjectProposals/{projectId}/submit` | Student bearer, team leader | Submit a draft for review |

### Admin student management

**ADMIN WEB DASHBOARD ONLY — NOT FOR FLUTTER STUDENT FLOWS**

All routes in this section require the Admin role (`Authorization: Bearer <adminAccessToken>`). They are intended for the Admin web dashboard. The Flutter student application must not call these endpoints.

| Method | Route | Authentication | Result |
|---|---|---|---|
| GET | `/api/Admin/Students` | Admin bearer | Lists and searches student accounts with filters and pagination |
| GET | `/api/Admin/Students/{userId}/profile` | Admin bearer | Returns the full profile for one student |
| PUT | `/api/Admin/Students/{userId}/status` | Admin bearer | Activates or deactivates a student account |

#### List students

`GET /api/Admin/Students?search=...&department=...&academicYear=...&isActive=true&page=1&pageSize=20`

Query parameters:

| Name | Type | Required | Rules |
|---|---|---|---|
| `search` | string | No | Case-insensitive partial match on first name, last name, email, or student number |
| `department` | string | No | Exact match on the student's department |
| `academicYear` | string | No | Exact match on the student's academic year |
| `isActive` | boolean | No | Filters active (`true`) or disabled (`false`) accounts |
| `page` | integer | No | 1-based page number; defaults to `1`; must be at least `1` |
| `pageSize` | integer | No | Defaults to `20`; must be between `1` and `100` |

Only accounts in the Student role are returned. Results are ordered newest first (`createdAt` descending, then `userId` ascending) and are paginated in the database. The total count is computed before pagination.

Success is `200`:

```json
{
  "items": [
    {
      "userId": "6f1a...",
      "email": "amina@example.edu",
      "firstName": "Amina",
      "lastName": "Hassan",
      "studentNumber": "20260042",
      "department": "Computer Science",
      "academicYear": "Year 3",
      "academicProfileComplete": true,
      "emailConfirmed": true,
      "isActive": true,
      "createdAt": "2026-10-01T12:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Invalid pagination returns `400`:

```json
{"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}
```

#### Student profile

`GET /api/Admin/Students/{userId}/profile`

Returns the same profile contract as the Flutter student profile endpoint, including teams and projects, for the requested student. Only accounts in the Student role are eligible.

Success is `200`. Unknown or non-student `userId` returns `404`:

```json
{"code":"student_not_found","message":"The student was not found."}
```

An unexpected backend failure returns `500` with `{"code":"profile_operation_failed","message":"..."}`.

#### Activate or deactivate a student

`PUT /api/Admin/Students/{userId}/status`

```json
{"isActive":false}
```

The request is idempotent: setting the current state succeeds without further changes. Only accounts in the Student role can be targeted. Setting `isActive` to `false` also revokes all of that student's refresh tokens, so existing sessions can no longer refresh. Reactivating the account does not restore revoked tokens; the student must sign in again.

Success is `200`:

```json
{"userId":"6f1a...","isActive":false}
```

Errors:

- `400 {"code":"invalid_status_payload","message":"The isActive value is required."}` when `isActive` is missing.
- `404 {"code":"student_not_found","message":"The student was not found."}` when the `userId` is unknown or not a Student.
- `500 {"code":"student_status_update_failed","message":"..."}` when the update cannot be persisted.

A disabled student is rejected from login, refresh, and OAuth token issuance, and protected Student endpoints return `403`:

```json
{"code":"account_disabled","message":"This account has been disabled."}
```

### Admin proposal review

**ADMIN WEB DASHBOARD ONLY — NOT FOR FLUTTER STUDENT FLOWS**

All routes in this section require the Admin role (`Authorization: Bearer <adminAccessToken>`). Admins can only see submitted proposals; Draft proposals are never returned.

| Method | Route | Authentication | Result |
|---|---|---|---|
| GET | `/api/Admin/ProjectProposals` | Admin bearer | Lists submitted proposals with optional status filter, search, and pagination |
| GET | `/api/Admin/ProjectProposals/{projectId}` | Admin bearer | Returns one proposal with full team details and review decision |
| PUT | `/api/Admin/ProjectProposals/{projectId}/review` | Admin bearer | Approves or rejects a proposal and writes an audit entry |

#### List proposals

`GET /api/Admin/ProjectProposals?status=PendingReview&search=...&page=1&pageSize=20`

| Name | Type | Required | Rules |
|---|---|---|---|
| `status` | string | No | `PendingReview` (default), `Approved`, or `Rejected`; any other value, including `Draft`, returns `400 invalid_status_filter` |
| `search` | string | No | Case-insensitive partial match on proposal title, team name, or team code; `%` and `_` are treated literally |
| `page` | integer | No | 1-based page number; defaults to `1`; must be at least `1` |
| `pageSize` | integer | No | Defaults to `20`; must be between `1` and `100` |

`PendingReview` proposals are ordered oldest submission first (`submittedAt` ascending, then `projectId`). Decided proposals are ordered most recently reviewed first (`reviewedAt` descending, then `projectId`).

Success is `200`:

```json
{
  "items": [
    {
      "projectId": 12,
      "title": "Campus Navigator",
      "status": "PendingReview",
      "submittedAt": "2026-11-10T09:30:00Z",
      "reviewedAt": null,
      "team": {
        "teamId": 4,
        "name": "Team Alpha",
        "teamCode": "A1B2C3D4E5",
        "memberCount": 3
      },
      "leaderName": "Amina Hassan"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Errors:

- `400 {"code":"invalid_status_filter","message":"Status must be PendingReview, Approved, or Rejected."}`
- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`

#### Proposal details

`GET /api/Admin/ProjectProposals/{projectId}`

Success is `200`. Team members are returned leader first, then by join time ascending. `review` is `null` while the proposal is `PendingReview`.

```json
{
  "projectId": 12,
  "title": "Campus Navigator",
  "description": "An indoor navigation app for new students.",
  "status": "PendingReview",
  "createdAt": "2026-11-09T14:00:00Z",
  "submittedAt": "2026-11-10T09:30:00Z",
  "team": {
    "teamId": 4,
    "name": "Team Alpha",
    "teamCode": "A1B2C3D4E5",
    "maxMembers": 5,
    "memberCount": 2,
    "members": [
      {
        "userId": "6f1a...",
        "firstName": "Amina",
        "lastName": "Hassan",
        "email": "amina@example.edu",
        "studentNumber": "20260042",
        "department": "Computer Science",
        "academicYear": "Year 3",
        "isLeader": true,
        "joinedAt": "2026-11-01T10:00:00Z"
      }
    ]
  },
  "review": null
}
```

After a decision, `review` contains the outcome:

```json
{
  "decision": "Rejected",
  "reason": "The scope is too broad for one semester.",
  "reviewedByUserId": "9c2b...",
  "reviewedByName": "Ada Admin",
  "reviewedAt": "2026-11-16T08:15:00Z"
}
```

Missing proposals and Draft proposals both return `404`:

```json
{"code":"proposal_not_found","message":"The proposal was not found."}
```

#### Approve or reject a proposal

`PUT /api/Admin/ProjectProposals/{projectId}/review`

```json
{
  "decision": "Rejected",
  "reason": "The scope is too broad for one semester."
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `decision` | string | Yes | `Approved` or `Rejected` |
| `reason` | string | Only when rejecting | Maximum 2000 characters; trimmed; empty becomes `null` |

On success the proposal moves from `PendingReview` to the chosen decision and `200` returns the same detail contract as the previous endpoint, including the new `review` object. The reviewer identity comes from the Admin access token, never from the request body, and is never returned by the Student API.

Errors:

- `404 {"code":"proposal_not_found","message":"The proposal was not found."}` for a missing or Draft proposal.
- `409 {"code":"proposal_not_pending_review","message":"Only a proposal pending review can be reviewed."}` when the proposal was already decided.
- `400 {"code":"invalid_decision","message":"Decision must be Approved or Rejected."}`
- `400 {"code":"rejection_reason_required","message":"A rejection reason is required."}`
- `400 {"code":"invalid_review_payload","message":"The review reason is too long."}`
- `500 {"code":"admin_proposal_operation_failed","message":"..."}`

Every successful decision writes an audit row with action `ProposalApproved` or `ProposalRejected`, entity `Project`, the admin user, and a short description that never contains the reason text.

### Admin supervisor assignment

These endpoints are Admin only. A `supervisorId` is a `SupervisorProfile` id (the value stored on `Project.SupervisorId`), not a user id. Supervisor list/detail/capacity/assignment endpoints only apply to users who currently have the `Supervisor` role; a `SupervisorProfile` whose user is no longer in the Supervisor role is treated as not found (`supervisor_not_found`). `assignedProjectsCount` is the number of projects whose `SupervisorId` equals that profile id, and `availableCapacity` is `max(0, maxProjects - assignedProjectsCount)`. A supervisor with `maxProjects = 0` has no capacity. The Admin can change only `maxProjects`; account and other profile fields are read-only in this feature.

#### List supervisors

`GET /api/Admin/Supervisors`

| Query | Type | Default | Rules |
|---|---|---|---|
| `search` | string | none | Case-insensitive contains match on first name, last name, email, department, and specialization; LIKE wildcards are escaped |
| `department` | string | none | Exact match after trimming |
| `isActive` | bool | none | Filters on the supervisor account status |
| `hasCapacity` | bool | none | `true` returns supervisors with `availableCapacity > 0`; `false` returns supervisors with `availableCapacity == 0` |
| `page` | int | 1 | Must be at least 1 |
| `pageSize` | int | 20 | 1 to 100 |

Results are ordered by last name, first name, then supervisor id.

```json
{
  "items": [
    {
      "supervisorId": 3,
      "userId": "6f1a...",
      "firstName": "Sara",
      "lastName": "Hassan",
      "email": "sara@example.edu",
      "isActive": true,
      "department": "Computer Science",
      "specialization": null,
      "researchInterests": null,
      "maxProjects": 4,
      "assignedProjectsCount": 1,
      "availableCapacity": 3
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Errors:

- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`

#### Supervisor details

`GET /api/Admin/Supervisors/{supervisorId}`

Returns the list fields plus the supervisor's assigned projects ordered by project id. Missing supervisors return `404 {"code":"supervisor_not_found","message":"The supervisor was not found."}`.

```json
{
  "supervisorId": 3,
  "userId": "6f1a...",
  "firstName": "Sara",
  "lastName": "Hassan",
  "email": "sara@example.edu",
  "isActive": true,
  "department": "Computer Science",
  "specialization": null,
  "researchInterests": null,
  "maxProjects": 4,
  "assignedProjectsCount": 1,
  "availableCapacity": 3,
  "assignedProjects": [
    {
      "projectId": 12,
      "title": "Campus Navigator",
      "status": "Approved",
      "teamId": 4,
      "teamName": "Team Alpha",
      "teamCode": "A1B2C3D4E5"
    }
  ]
}
```

#### Update supervisor capacity

`PUT /api/Admin/Supervisors/{supervisorId}/max-projects`

```json
{
  "maxProjects": 4
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `maxProjects` | int | Yes | 0 to 20; `null` or missing is rejected |

Success returns `200` with the supervisor detail contract. If the value equals the current value, the call succeeds and writes no audit row.

Errors:

- `404 {"code":"supervisor_not_found","message":"The supervisor was not found."}`
- `400 {"code":"invalid_capacity_payload","message":"maxProjects is required and must be between 0 and 20."}`
- `409 {"code":"capacity_below_assigned_projects","message":"maxProjects cannot be lower than the supervisor's assigned projects count."}`

A successful change writes an audit row with action `SupervisorCapacityUpdated` and entity `SupervisorProfile`.

#### List unassigned approved projects

`GET /api/Admin/ProjectAssignments/unassigned`

| Query | Type | Default | Rules |
|---|---|---|---|
| `search` | string | none | Case-insensitive contains match on project title, team name, and team code; LIKE wildcards are escaped |
| `page` | int | 1 | Must be at least 1 |
| `pageSize` | int | 20 | 1 to 100 |

Only projects with status `Approved` and no supervisor are returned, ordered by `reviewedAt` ascending (longest waiting first) then project id.

```json
{
  "items": [
    {
      "projectId": 12,
      "title": "Campus Navigator",
      "reviewedAt": "2026-11-16T08:15:00Z",
      "team": {
        "teamId": 4,
        "name": "Team Alpha",
        "teamCode": "A1B2C3D4E5",
        "memberCount": 2
      },
      "leaderName": "Amina Hassan"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Errors:

- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`

#### Assign a supervisor to an approved project

`PUT /api/Admin/ProjectAssignments/{projectId}`

```json
{
  "supervisorId": 3
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `supervisorId` | int | Yes | At least 1; must identify an existing `SupervisorProfile` |

Success returns `200` with the project, its team summary, and the supervisor with counts computed after the assignment. Reassignment from another supervisor is allowed and only the new supervisor's capacity is checked.

```json
{
  "projectId": 12,
  "title": "Campus Navigator",
  "status": "Approved",
  "team": {
    "teamId": 4,
    "name": "Team Alpha",
    "teamCode": "A1B2C3D4E5",
    "memberCount": 2
  },
  "supervisor": {
    "supervisorId": 3,
    "userId": "6f1a...",
    "firstName": "Sara",
    "lastName": "Hassan",
    "email": "sara@example.edu",
    "maxProjects": 4,
    "assignedProjectsCount": 1,
    "availableCapacity": 3
  }
}
```

Rules are evaluated in this order:

- `404 {"code":"project_not_found","message":"The project was not found."}`
- `409 {"code":"project_not_approved","message":"Only approved projects can be assigned to a supervisor."}`
- `404 {"code":"supervisor_not_found","message":"The supervisor was not found."}`
- `409 {"code":"supervisor_inactive","message":"The supervisor account is inactive."}`
- Assigning the same supervisor again returns `200` and writes no audit row.
- `409 {"code":"supervisor_capacity_reached","message":"The supervisor has reached the maximum number of projects."}`
- `400 {"code":"invalid_supervisor_payload","message":"supervisorId is required and must be at least 1."}`

A new assignment writes audit action `SupervisorAssigned`; moving a project from another supervisor writes `SupervisorReassigned`. Both use entity `Project` and the Admin id from the token.

### Admin assigned projects

These endpoints are ADMIN WEB DASHBOARD ONLY — NOT FOR FLUTTER STUDENT FLOWS.

#### List assigned approved projects

`GET /api/Admin/AssignedProjects`

Returns only projects where `Status` is `Approved` and `SupervisorId` is not null. Draft, PendingReview, Rejected, and approved projects without a supervisor are not returned. Approved projects without a supervisor are available from `GET /api/Admin/ProjectAssignments/unassigned`.

| Query | Type | Default | Rules |
|---|---|---|---|
| `title` | string | none | Optional. Trimmed, case-insensitive contains match on project title; LIKE wildcards are escaped |
| `teamCode` | string | none | Optional. Trimmed, case-insensitive contains match on team code (`Team.TeamCode`); LIKE wildcards are escaped |
| `page` | int | 1 | Must be at least 1 |
| `pageSize` | int | 20 | 1 to 100 |

If both `title` and `teamCode` are supplied, both filters apply (AND). If neither is supplied, all approved projects with a supervisor are returned.

Projects are ordered by `reviewedAt` descending, then `projectId` ascending. Team members are ordered by leader first, then `joinedAt` ascending, then `userId`.

```json
{
  "items": [
    {
      "projectId": 12,
      "title": "Campus Atlas",
      "description": "A graduation project management platform.",
      "reviewedAt": "2026-02-11T10:00:00Z",
      "team": {
        "teamId": 5,
        "name": "Atlas",
        "teamCode": "A1B2C3D4E5",
        "maxMembers": 5,
        "memberCount": 2,
        "members": [
          {
            "userId": "a1b2c3d4",
            "firstName": "Alex",
            "lastName": "Morgan",
            "fullName": "Alex Morgan",
            "isLeader": true,
            "roleLabel": "Team lead"
          },
          {
            "userId": "e5f6g7h8",
            "firstName": "Robin",
            "lastName": "Ellis",
            "fullName": "Robin Ellis",
            "isLeader": false,
            "roleLabel": "Member"
          }
        ]
      },
      "supervisor": {
        "supervisorId": 3,
        "userId": "supervisor-1",
        "firstName": "Layla",
        "lastName": "Nasser",
        "email": "layla@example.edu",
        "maxProjects": 10,
        "assignedProjectsCount": 3,
        "availableCapacity": 7
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

`roleLabel` is `"Team lead"` when `isLeader` is true, otherwise `"Member"`. It is derived from `IsLeader` only (the data model has no per-member role beyond leader/member). Member objects include `userId`, name fields, `fullName`, `isLeader`, and `roleLabel` only; the Admin web app opens a student's record using `member.userId` with `GET /api/Admin/Students/{userId}/profile`.

The supervisor object reuses the existing project-assignment supervisor contract (`supervisorId`, `userId`, `firstName`, `lastName`, `email`, `maxProjects`, `assignedProjectsCount`, `availableCapacity`). Projects assigned to an inactive supervisor account are still returned.

Errors:

- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`

An empty result returns `200` with `"items": []` and `"totalCount": 0`. This endpoint is read-only and writes no audit row.

### Admin staff role management

These endpoints are Admin only and manage existing Admin/Supervisor role changes. The `userId` is the ASP.NET Identity user id. Only `Admin` and `Supervisor` are valid roles.

#### Update staff role

`PUT /api/Admin/Staff/{userId}/role`

```json
{
  "role": "Supervisor"
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `role` | string | Yes | Case-insensitive `Admin` or `Supervisor` |

Success returns `200`:

```json
{
  "userId": "6f1a...",
  "email": "staff@example.edu",
  "firstName": "Sara",
  "lastName": "Hassan",
  "isActive": true,
  "role": "Supervisor",
  "supervisorId": 3,
  "supervisor": {
    "supervisorId": 3,
    "userId": "6f1a...",
    "firstName": "Sara",
    "lastName": "Hassan",
    "email": "staff@example.edu",
    "isActive": true,
    "department": "Computer Science",
    "specialization": "AI",
    "researchInterests": "Machine learning",
    "maxProjects": 4,
    "assignedProjectsCount": 0,
    "availableCapacity": 4,
    "assignedProjects": []
  }
}
```

Rules and responses:

- `404 {"code":"user_not_found","message":"The user was not found."}` when the target user does not exist.
- `409 {"code":"user_not_staff","message":"Only Admin and Supervisor accounts can have their role changed."}` when the target is not currently an Admin or Supervisor.
- `400 {"code":"invalid_role","message":"Role must be Admin or Supervisor."}` for invalid role values.
- `409 {"code":"cannot_change_own_role","message":"You cannot change your own role."}`.
- If the requested role is the same as the current role, returns `200` with the current state and does not revoke tokens or write an audit row.
- `409 {"code":"user_inactive","message":"The user account is inactive."}`.
- `409 {"code":"protected_admin","message":"The seeded admin account cannot have its role changed."}` for the configured seed admin.
- Supervisor -> Admin: `409 {"code":"supervisor_has_assigned_projects","message":"The supervisor cannot be changed to Admin while assigned to projects."}` when the supervisor still has assigned projects. On success, the Supervisor role is removed, Admin is added, the existing `SupervisorProfile` row is kept unchanged, refresh tokens are revoked, and `UserPromotedToAdmin` is written (`EntityName` = `ApplicationUser`, `EntityId` = target user id). Audit rows do not store IP addresses.
- Admin -> Supervisor: `409 {"code":"last_admin_cannot_be_demoted","message":"The last active admin cannot be changed to Supervisor."}` if demoting the active Admin would leave zero active Admins.
- Admin -> Supervisor requires an existing `SupervisorProfile`. If the user has a `SupervisorProfile`, it is reused unchanged (`MaxProjects` and other profile fields are not modified). If the user has no `SupervisorProfile`, the request returns `409 {"code":"supervisor_profile_required","message":"This account has no supervisor profile, so it cannot be changed to Supervisor."}` and no role/profile/token/audit write occurs.
- On a successful Admin -> Supervisor change, Admin is removed, Supervisor is added, refresh tokens are revoked, and `AdminDemotedToSupervisor` is written (`EntityName` = `ApplicationUser`, `EntityId` = target user id, description `"Role changed from Admin to Supervisor."`).
- `400 {"code":"invalid_role_payload","message":"Role is required."}` when the request body is missing or role is missing.
- `500 {"code":"staff_role_update_failed","message":"The staff role update could not be completed."}` when the operation fails.

The role change, refresh-token revocation, and audit write are performed atomically.

#### List admins

`GET /api/Admin/Staff/admins`

| Query | Type | Default | Rules |
|---|---|---|---|
| `search` | string | none | Case-insensitive contains match on first name, last name, and email; LIKE wildcards are escaped |
| `isActive` | bool | none | Filters on account status |
| `page` | int | 1 | Must be at least 1 |
| `pageSize` | int | 20 | 1 to 100 |

Returns only users who currently have the `Admin` role. Results are ordered by last name, first name, then user id. `hasSupervisorProfile` tells the dashboard whether that Admin already has a supervisor profile; if it is `false`, converting that Admin to `Supervisor` will return `409 supervisor_profile_required`.

```json
{
  "items": [
    {
      "userId": "6f1a...",
      "email": "admin@example.edu",
      "firstName": "Seed",
      "lastName": "Admin",
      "isActive": true,
      "createdAt": "2026-01-01T00:00:00Z",
      "isSeedAdmin": true,
      "isCurrentUser": false,
      "hasSupervisorProfile": false
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Errors:

- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`
- `500 {"code":"staff_list_failed","message":"The admin staff list could not be loaded."}`

### Admin profile

**ADMIN WEB DASHBOARD ONLY — NOT FOR FLUTTER STUDENT FLOWS**

All protected routes require a valid bearer token with the `Admin` role. The current admin id is read only from the JWT `ClaimTypes.NameIdentifier` (or `sub`) claim; no `userId` is accepted from the client. The two email-change confirmation routes are anonymous browser/form endpoints because the admin opens the link from the inbox without a JWT.

| Method | Route | Authentication | Result |
|---|---|---|---|
| GET | `/api/Admin/Profile` | Admin bearer | Returns the current admin's basic profile |
| PUT | `/api/Admin/Profile` | Admin bearer | Updates first and last name |
| POST | `/api/Admin/Profile/password` | Admin bearer | Changes the current admin's password |
| POST | `/api/Admin/Profile/email-change` | Admin bearer | Sends a confirmation link to the new email |
| GET | `/api/Admin/Profile/confirm-email-change?userId=...&newEmail=...&token=...` | Public/browser | Displays an HTML confirmation form |
| POST | `/api/Admin/Profile/confirm-email-change` | Public form | Confirms the email change; expects `application/x-www-form-urlencoded` |

#### Get admin profile

`GET /api/Admin/Profile` returns `200`:

```json
{
  "fullName": "Super Admin",
  "email": "admin@capnexa.local",
  "createdAt": "2026-01-01T00:00:00Z"
}
```

The response contains only `fullName`, `email`, and `createdAt`. `fullName` is the trimmed `FirstName + " " + LastName`. This endpoint is read-only and writes no audit row.

#### Update admin profile

`PUT /api/Admin/Profile` accepts:

```json
{
  "firstName": "Super",
  "lastName": "Admin"
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `firstName` | string | Yes | 2-100 characters after trimming |
| `lastName` | string | Yes | 2-100 characters after trimming |

Success returns `200` with the same three-property profile shape as `GET /api/Admin/Profile` and the updated `fullName`; `email` and `createdAt` are unchanged. Names are trimmed before saving. If the trimmed values equal the current values, the request returns `200` with the current profile and writes no audit row. Email, UserName, roles, `isActive`, and all other fields cannot be changed through this endpoint.

A successful change writes one `AdminProfileUpdated` audit row (`EntityName` = `ApplicationUser`, `EntityId` and `UserId` = admin id). The description does not contain the old or new names. The profile update and audit write use the existing audited-write pattern with one `CommitAsync` call on the audit repository followed by the surrounding transaction commit. Audit rows do not store IP addresses because the `AuditLog` model has no IP field.

#### Change admin password

`POST /api/Admin/Profile/password` accepts:

```json
{
  "currentPassword": "OldPass123!",
  "newPassword": "NewPass123!",
  "confirmPassword": "NewPass123!"
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `currentPassword` | string | Yes | Always required and verified |
| `newPassword` | string | Yes | 8-100 characters |
| `confirmPassword` | string | Yes | Must equal `newPassword` |

Success returns `204 No Content` with an empty body. It revokes all refresh tokens of that admin, so the client must sign in again. Other users' refresh tokens are not affected. It writes one `AdminPasswordChanged` audit row (`EntityName` = `ApplicationUser`, `EntityId` and `UserId` = admin id); the description contains no password data. The password change, token revocation, and audit write follow the existing audited-write pattern with one audit-repository `CommitAsync` call and one surrounding transaction commit. Audit rows do not store IP addresses.

This action uses the existing `auth` rate-limit policy; rate limiting returns `429` with no JSON body.

#### Request admin email change

`POST /api/Admin/Profile/email-change` accepts:

```json
{
  "newEmail": "new@example.com",
  "currentPassword": "OldPass123!"
}
```

| Field | Type | Required | Rules |
|---|---|---|---|
| `newEmail` | string | Yes | Valid email address, at most 256 characters; trimmed before use |
| `currentPassword` | string | Yes | Always verified |

The current password is verified, then a confirmation link is generated and sent to the **new** email address. The link points to `/api/Admin/Profile/confirm-email-change`, with `userId`, `newEmail`, and `token` query values, and is built from the absolute HTTPS `AppUrls:ApiBaseUrl` setting. The stored email is not changed at this step and no audit row is written.

Success returns `200`:

```json
{
  "code": "email_change_confirmation_sent",
  "message": "A confirmation link was sent to the new email address."
}
```

If the requested email equals the current email, no email is sent and the response is `200`:

```json
{
  "code": "email_unchanged",
  "message": "The requested email is already your current email."
}
```

This action also uses the `auth` rate-limit policy; rate limiting returns `429` with no JSON body.

#### Confirm admin email change

`GET /api/Admin/Profile/confirm-email-change` requires `userId`, `newEmail`, and `token` query values. Missing or blank values return `400 invalid_confirmation`. With valid values, it returns an HTML form that posts to `/api/Admin/Profile/confirm-email-change` with hidden `UserId`, `NewEmail`, and `Token` fields. The values are HTML-encoded, the response sets `Cache-Control: no-store`, `Referrer-Policy: no-referrer`, and a restrictive `Content-Security-Policy`, and this GET makes no service or database call.

`POST /api/Admin/Profile/confirm-email-change` accepts form URL encoding with these fields:

| Field | Type | Required | Rules |
|---|---|---|---|
| `UserId` | string | Yes | ASP.NET Identity user id from the confirmation link |
| `NewEmail` | string | Yes | Valid email address, at most 256 characters |
| `Token` | string | Yes | Change-email token from the confirmation link |

The target user must exist and currently have the Admin role; otherwise the response is the generic `400 email_change_token_invalid_or_expired`, which does not reveal account existence or role. The account must be active. The token is verified by Identity against the new email. The UserName is not changed automatically: it is changed only when it currently equals the old email (case-insensitive), preserving configured names such as the seeded admin's `admin`. Login resolves accounts by email, so the new email works for sign-in and the old one no longer does.

On success, the email change revokes all of that admin's refresh tokens, so the client must sign in again. It writes one `AdminEmailChanged` audit row (`EntityName` = `ApplicationUser`, `EntityId` and `UserId` = admin id); the description contains neither the old nor the new email. The email change, token revocation, and audit write use one audit-repository `CommitAsync` call and one surrounding transaction commit. Audit rows do not store IP addresses.

Success returns `200`:

```json
{
  "code": "email_change_confirmed",
  "message": "Your email address was updated successfully."
}
```

#### Admin profile errors

All business errors use `{ "code": "...", "message": "..." }`.

| Status | Code | Message | Applies to |
|---|---|---|---|
| 401 | empty body | none | Missing `NameIdentifier`/`sub` claim on protected routes |
| 403 framework | empty body | none | Valid JWT without the Admin role on protected routes |
| 404 | `admin_not_found` | The admin account was not found. | Protected routes when the user does not exist or is not an Admin |
| 403 | `account_disabled` | This account has been disabled. | Protected routes and confirm POST when the account is inactive |
| 400 | `invalid_profile_payload` | First name and last name must be between 2 and 100 characters. | PUT after trimming |
| 400 | `profile_update_failed` | The requested profile operation could not be completed. | PUT when `UpdateAsync` fails |
| 400 | `current_password_incorrect` | The current password is incorrect. | Password change and email-change request |
| 400 | `password_policy_failed` | The new password does not meet the account password requirements. | Password change |
| 400 | `password_unchanged` | The new password must be different from the current password. | Password change |
| 400 | `email_unchanged` | The requested email is already your current email. | Email-change request (returns `200`, not an error status) |
| 409 | `email_already_in_use` | This email address is already in use. | Email-change request and confirm POST when the email or UserName belongs to another account |
| 503 | `email_service_unavailable` | Email confirmation is temporarily unavailable. Please try again later. | Email-change request when SMTP sending fails |
| 400 | `invalid_confirmation` | The confirmation link is invalid or incomplete. | Confirm GET with a missing or blank query value |
| 400 | `email_change_token_invalid_or_expired` | The email confirmation link is invalid or has expired. | Confirm POST with an invalid token, expired token, unknown user, or non-Admin user |
| 400 | ValidationProblemDetails | automatic | DTO validation failures such as mismatched `confirmPassword` |
| 429 | no JSON body | none | `auth` rate limit on password change and email-change request |

### Sample endpoint

`GET /WeatherForecast` is scaffold/sample functionality, not a CAPNEXA business feature.

## 4. Request and response details

### Register

`POST /api/Identity/Auth/register`

```json
{
  "firstName": "Amina",
  "lastName": "Hassan",
  "email": "amina@example.edu",
  "studentNumber": "20260042",
  "department": "Computer Science",
  "academicYear": "Year 3",
  "password": "ExamplePass123!",
  "confirmPassword": "ExamplePass123!"
}
```

Success is `200` with `message` and `emailConfirmationSent`. If SMTP is temporarily unavailable, the account remains created and the response has `emailConfirmationSent: false`; Flutter should show the resend-confirmation option instead of retrying registration. Duplicate email or student number returns `409`. Validation or password-policy errors return `400`.

### Resend registration confirmation

`POST /api/Identity/Auth/resend-confirmation`

```json
{"email":"amina@example.edu"}
```

Returns a generic `200` message whether or not the address belongs to an unconfirmed account. SMTP failure returns `503`; the user can try again later.

### Login

`POST /api/Identity/Auth/login`

```json
{"email":"amina@example.edu","password":"ExamplePass123!"}
```

Success returns:

```json
{
  "accessToken": "<jwt>",
  "tokenType": "Bearer",
  "expiresInSeconds": 900,
  "refreshToken": "<opaque-refresh-token>",
  "user": {
    "id": "<identity-id>",
    "email": "amina@example.edu",
    "firstName": "Amina",
    "lastName": "Hassan",
    "roles": ["Student"]
  }
}
```

Store both tokens securely. Login rejects incorrect credentials, inactive accounts, or unconfirmed email.

### OAuth callback and refresh

OAuth is a browser/deep-link redirect, not a Dio JSON request. On success, the configured callback receives `#auth=<base64url-encoded-json>`. Decode it to get the same camelCase `AuthResponse` returned by password login. Remove the fragment from the visible navigation state and never log it. Set `Frontend:OAuthCallbackUrl` to the Flutter app's registered deep link; if omitted, the local web callback is used.

Refresh request: `POST /api/Identity/Auth/refresh` with `{"refreshToken":"<current-refresh-token>"}`. On success, replace both stored tokens; refresh tokens rotate. Invalid, expired, or reused token returns `401`.

### Get student profile

`GET /api/Student/Profile`

Example response:

```json
{
  "userId": "<identity-id>",
  "email": "amina@example.edu",
  "emailConfirmed": true,
  "firstName": "Amina",
  "lastName": "Hassan",
  "isActive": true,
  "createdAt": "2026-11-09T12:00:00Z",
  "academicProfileComplete": false,
  "studentNumber": null,
  "department": null,
  "academicYear": null,
  "level": null,
  "teams": []
}
```

The example shows an external account before onboarding. Completed academic values are returned when available. Phone number is deliberately absent from student profile request and response DTOs. ASP.NET Identity's phone properties and database fields are preserved and are not modified by profile API updates.

### Complete academic profile

`POST /api/Student/Profile/complete`

```json
{
  "studentNumber": "20260042",
  "department": "Computer Science",
  "academicYear": "Year 3",
  "level": "Level 3"
}
```

`level` can be omitted or null. Success is `200` with the updated student profile, including `academicProfileComplete: true`. Duplicate student number returns `409 student_number_already_in_use`. A second completion attempt returns `409 academic_profile_already_completed`; completed data is not edited through this onboarding endpoint. Invalid or missing required fields return `400`.

### Update basic profile

`PUT /api/Student/Profile`

```json
{"firstName":"Amina","lastName":"Hassan"}
```

Only first and last names are editable here. Academic fields are not changed through this endpoint, and phone number is not accepted by this profile API.

### Password maintenance

`POST /api/Student/Profile/password`

```json
{"currentPassword":"OldPass123!","newPassword":"NewPass123!","confirmPassword":"NewPass123!"}
```

For an existing password account, `currentPassword` is required. A confirmed external account can set its first password without `currentPassword`. Success is `204`; changing password revokes refresh tokens, so sign in again. Invalid current password or password policy returns `400`.

### Email change

Request: `POST /api/Student/Profile/email-change` with `{"newEmail":"new@example.edu"}`. Backend emails a confirmation link; the email is not changed until confirmation. The linked page displays a form and posts URL-encoded fields `UserId`, `NewEmail`, `Token` to `/api/Student/Profile/confirm-email-change`.

## Team management

All team routes require a Student bearer token and a completed academic profile. Any academic year is allowed. The maximum is five members including the leader. A student may belong to one team at a time. The backend generates the invite code and sets the creator as leader; Flutter must not submit `maxMembers`, `teamId` to join, or a leader flag.

### Create a team

`POST /api/Student/Teams`

```json
{"name":"Team Alpha"}
```

Success: `200 TeamDto`; the creator is added as leader. `403 profile_completion_required` if profile completion is missing; `409 student_already_in_team` if the student already belongs to a team.

### Get my team

`GET /api/Student/Teams/me`

Success: `200 TeamDto` containing `teamId`, `name`, `teamCode`, `maxMembers`, `memberCount`, and a `members` array. Each member includes user ID, first/last name, student number, `isLeader`, and `joinedAt`. `404 team_not_found` if the student is not on a team.

### Join a team

`POST /api/Student/Teams/join`

```json
{"teamCode":"A1B2C3D4E5"}
```

Success: `200 TeamDto` with updated member list. Errors: `403 profile_completion_required`; `404 team_not_found`; `409 student_already_in_team` or `team_full` when the team already has five members.

### Leave a team

`POST /api/Student/Teams/leave`

No request body. Success: `204 No Content`. A leader receives `409 team_leader_cannot_leave`; leadership transfer is not in this first version. A student with no team receives `404 team_not_found`.

The database enforces one membership per student, unique invite codes, and unique student/team membership pairs. Team operations use the generic repository and do not open explicit transactions. The five-member limit is checked before each join; simultaneous join requests could race, so strict concurrency-safe capacity enforcement would require a database-level atomic counter or transaction in a later change. Leadership transfer and team deletion are not implemented yet.

## Project proposals

All proposal endpoints require a Student bearer token, a complete academic profile, and team membership. Every team has one active proposal at a time. Any team member can create or edit the team's draft, but only the team leader can submit it for review. All team members can view the team's proposal attempts. A rejected attempt remains in the list with its rejection reason, and any team member can create a new draft from scratch. Submitted proposals cannot be edited through the student API.

### List proposal attempts

`GET /api/Student/ProjectProposals`

Returns `200` with an array of proposals, newest first. Each item contains `projectId`, `teamId`, `title`, `description`, `status`, `rejectionReason`, `createdAt`, and `submittedAt`. Returns `409 team_required` when the student is not on a team.

### Create a proposal draft

`POST /api/Student/ProjectProposals`

```json
{"title":"Campus Helper","description":"A mobile application that helps students find campus services and announcements."}
```

Title is required and must be 3–250 characters. Description is required and must be 10–4000 characters. Success is `200` with the created proposal in `Draft` status. Returns `409 active_proposal_exists` if the team already has a draft, submitted, or approved proposal.

### Edit a draft

`PUT /api/Student/ProjectProposals/{projectId}`

Uses the same JSON body and field limits as draft creation. Success is `200` with the updated proposal. Any team member can edit a draft belonging to their team.

### Submit for review

`POST /api/Student/ProjectProposals/{projectId}/submit`

No request body. Success is `200` with status `PendingReview` and a `submittedAt` timestamp. Only the team leader can submit a complete draft. Other team members receive `403 team_leader_required`. A rejected proposal is not edited or resubmitted; create a new proposal instead. Review decisions and setting `rejectionReason` will be provided by the proposal-review feature.

Common errors: `403 profile_completion_required`, `403 account_disabled`, `403 team_leader_required`, `404 proposal_not_found`, `409 team_required`, `409 active_proposal_exists`, and `409 proposal_not_editable`.

## 5. Errors Flutter should handle

- `400`: invalid request, validation failure, or profile completion issue.
- `401`: missing/invalid access token or failed login/refresh.
- `403`: account disabled or insufficient role. The current original backend does not yet have additional student feature endpoints requiring an incomplete-profile gate.
- `409`: duplicate email/student number or repeated academic-profile completion.
- `503`: email service unavailable for email-change request.

Auth errors generally return `{ "message": "..." }`. Profile business errors generally return `{ "code": "...", "message": "..." }`.

## 6. Dio integration notes

Use one Dio client with the API origin as `baseUrl`; append full route paths above. Add an interceptor for bearer token on protected calls. Do not log auth request/response bodies because they contain credentials and tokens. On an access-token `401`, refresh once, store the rotated pair, and retry the original request once. Avoid refresh retry loops.

```dart
final dio = Dio(BaseOptions(
  baseUrl: 'https://10.0.2.2:7072', // adjust for emulator/device/deployment
  connectTimeout: const Duration(seconds: 15),
  receiveTimeout: const Duration(seconds: 15),
  headers: {'Accept': 'application/json'},
));

final response = await dio.get(
  '/api/Student/Profile',
  options: Options(headers: {'Authorization': 'Bearer $accessToken'}),
);
final complete = response.data['academicProfileComplete'] as bool;
```

Use platform secure storage for access/refresh tokens. OAuth and email confirmation are browser/deep-link flows, not ordinary JSON requests.

## 7. Backend feature roadmap

These are planned backend features, not available endpoints in the current API. Build them in this order because each stage depends on earlier data and permissions.

1. **Team management**: backend routes for create, join, leave, and member listing are implemented. Flutter must still connect its screens to these routes. Leadership transfer and team deletion are future work.
2. **Project proposal**: draft creation/editing, submission, listing of proposal attempts, and Admin review decisions are implemented. A web dashboard screen must still be connected to the Admin review endpoints.
3. **Supervisor assignment**: the Admin side (supervisor capacity management and approved-project assignment) is implemented. Supervisor account creation and Supervisor-area endpoints are not implemented yet.
4. **Milestones**: create ordered milestones, due dates, status, and project progress.
5. **Submissions and file versions**: upload files to milestones, maintain versions, status, and submission history.
6. **Review and grading**: supervisor comments, grade, revision requests, and review history.
7. **Notifications**: list user notifications and mark read; generate events from project workflow changes.
8. **Student dashboard summary**: aggregate team, project, milestones, deadlines, submissions, and feedback.
9. **Similarity analysis**: process submitted documents, persist results, and return match details.
10. **Audit history**: record and provide authorized access to important administrative/workflow events.

Each future student feature endpoint must check that the authenticated user has the Student role and a completed academic profile. If incomplete, return `403` with `{ "code": "profile_completion_required", "message": "Complete your academic profile before using this feature." }`. Keep profile read/completion and account-maintenance endpoints available during onboarding. Admin dashboard endpoints remain governed by Admin authorization and are not blocked by student onboarding.

## 8. Admin audit log

**ADMIN WEB DASHBOARD ONLY — NOT FOR FLUTTER STUDENT FLOWS**

These endpoints provide read-only access to the general business `AuditLog` only. They exclude security audit events. Reading the audit log never creates another audit row. `entityType` is the general audit entity name such as `Project`, `Team`, `ApplicationUser`, or `SupervisorProfile`, and `entityId` is always compared as a string and is never parsed as an integer.

### List audit log entries

`GET /api/Admin/AuditLogs`

| Query | Type | Default | Rules |
|---|---|---|---|
| `action` | string | none | Exact match after trimming; must be one of the 18 actions returned by the actions endpoint |
| `entityType` | string | none | Exact match after trimming against the general audit entity name |
| `entityId` | string | none | Exact string match after trimming; never parsed as an integer |
| `userId` | string | none | Exact match after trimming against the actor user id |
| `from` | DateTime | none | Inclusive lower bound on `createdAt` |
| `to` | DateTime | none | Inclusive upper bound on `createdAt` |
| `page` | int | 1 | Must be at least 1 |
| `pageSize` | int | 20 | 1 to 100 |

String filters are trimmed and blank values are ignored. `from` and `to` are inclusive. A `DateTimeKind.Unspecified` value is treated as UTC, and a `DateTimeKind.Local` value is converted to UTC before querying. A date-only `to` value such as `2026-11-16` means the start of that day (`00:00:00` UTC); it is not extended to the end of the day. If `from` is later than `to`, the request is rejected.

Results are ordered by `createdAt` descending, then `id` descending. The total count is calculated before paging, and paging is performed by the database. `actorName` is the active user's first and last name joined with a space; it is `null` when the user no longer exists or the audit row has no user id. Responses never include an IP address field.

```json
{
  "items": [
    {
      "id": 42,
      "action": "ProposalApproved",
      "entityType": "Project",
      "entityId": "12",
      "userId": "6f1a...",
      "actorName": "Ada Admin",
      "description": "Project proposal approved.",
      "createdAt": "2026-11-16T08:15:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Errors:

- `400 {"code":"invalid_action_filter","message":"Action must be one of the supported audit log actions."}`
- `400 {"code":"invalid_date_range","message":"From must be less than or equal to To."}`
- `400 {"code":"invalid_pagination","message":"Page must be at least 1 and pageSize must be between 1 and 100."}`
- `500 {"code":"admin_audit_log_operation_failed","message":"The audit log operation could not be completed."}`

### Audit log entry details

`GET /api/Admin/AuditLogs/{id}`

Returns the same item contract as the list endpoint. Missing rows return `404 {"code":"audit_log_not_found","message":"The audit log entry was not found."}`.

```json
{
  "id": 42,
  "action": "ProposalApproved",
  "entityType": "Project",
  "entityId": "12",
  "userId": "6f1a...",
  "actorName": "Ada Admin",
  "description": "Project proposal approved.",
  "createdAt": "2026-11-16T08:15:00Z"
}
```

### Supported audit log actions

`GET /api/Admin/AuditLogs/actions`

Returns exactly the 20 general audit actions in a stable order, grouped for dashboard filters. This route is not captured by the numeric detail route.

```json
{
  "actions": [
    { "action": "StudentActivated", "group": "Admin" },
    { "action": "StudentDeactivated", "group": "Admin" },
    { "action": "ProposalApproved", "group": "Admin" },
    { "action": "ProposalRejected", "group": "Admin" },
    { "action": "SupervisorCapacityUpdated", "group": "Admin" },
    { "action": "SupervisorAssigned", "group": "Admin" },
    { "action": "SupervisorReassigned", "group": "Admin" },
    { "action": "UserPromotedToAdmin", "group": "Admin" },
    { "action": "AdminDemotedToSupervisor", "group": "Admin" },
    { "action": "StudentProfileUpdated", "group": "StudentAccount" },
    { "action": "PasswordChanged", "group": "StudentAccount" },
    { "action": "AcademicProfileCompleted", "group": "StudentAccount" },
    { "action": "EmailChangeRequested", "group": "StudentAccount" },
    { "action": "EmailChanged", "group": "StudentAccount" },
    { "action": "TeamCreated", "group": "TeamsAndProposals" },
    { "action": "TeamJoined", "group": "TeamsAndProposals" },
    { "action": "TeamLeft", "group": "TeamsAndProposals" },
    { "action": "ProjectProposalCreated", "group": "TeamsAndProposals" },
    { "action": "ProjectProposalUpdated", "group": "TeamsAndProposals" },
    { "action": "ProjectProposalSubmitted", "group": "TeamsAndProposals" }
  ]
}
```
