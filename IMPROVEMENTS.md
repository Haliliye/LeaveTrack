# LeaveTrack — Improvement Items

Analysis of the current codebase: strengths, gaps, and a prioritized backlog.
Use this as a living checklist — check items off as they are completed and add new findings as they appear.

**Stack snapshot:** .NET 8 (CQRS + DDD) · MongoDB · JWT roles · React/Vite SPA
**What's already strong:** Clear aggregate boundaries and leave status machine; claim-based identity on most leave endpoints; CQRS pending-approvals read model; password hashing (Identity PBKDF2); FluentValidation pipeline; readable architecture section in the main README.

---

---

## Bugs found during manual testing (not in original review)

| Item | Status | Notes |
|---|---|---|
| `DateRange` / `DateOnly` MongoDB serialization | ✅ Fixed | Same root cause as the pre-existing `LeaveBalance` fix: `DateRange` is an immutable value object with only a private, parameterized constructor, so it needed an explicit `BsonClassMap` with `MapCreator`. Also registered a custom `DateOnlyStringSerializer` (the installed MongoDB.Driver version has no built-in one) so `DateOnly` fields round-trip as plain `"yyyy-MM-dd"` strings instead of an opaque nested document. |
| `registerEmployee()` missing auth header | ✅ Fixed | The API client's `registerEmployee` call never attached the bearer token, so HR's "create staff account" flow always looked anonymous to the backend and got rejected by the new H4 check. |
| Manager/HR leave requests stranded with no approver | ✅ Fixed | Manager and HR accounts are created with `managerId: null`, so their own leave requests would sit at `PendingManagerApproval` forever — nobody's `ManagerId` matches `null`, so the request never appears in anyone's queue. `LeaveRequest.Create` now takes `requesterHasManager`; when false, the request starts at `PendingHrApproval` directly. Also added a same-employee guard on both `ApproveByManager` and `ApproveByHr` so nobody (accidentally or otherwise) approves their own request. |
| "Ghost" rows stuck in the approval queue | ✅ Fixed | `LeaveApprovedByHrEventHandler` deleted the `pending_approvals_view` row *after* updating the employee's balance — if that balance update threw (e.g. a version conflict from the new M11 optimistic-concurrency check), the row was never removed, even though the underlying request was already `Approved`. Clicking Approve on it again then failed with a confusing "Cannot transition from Approved" error. Reordered so the read-model cleanup always runs first and unconditionally; the balance update is now best-effort with logging on failure, consistent with the accepted H7 eventual-consistency tradeoff. **Any already-orphaned rows from before this fix need a one-time manual cleanup** — delete them from `pending_approvals_view` in Compass if you hit this. |
| M11's version check permanently rejected every pre-existing record | ✅ Fixed | Documents created before the `Version` field existed on `AggregateRoot` have no `"version"` element at all. MongoDB's `{ version: 0 }` equality filter does **not** match a missing field, so every update against any record created before this change looked like a permanent, unrecoverable concurrency conflict — including on the very first legitimate update attempt. Both repositories' version filter now also matches "field doesn't exist" when the expected version is 0. |

---

## How to read this document

| Severity | Meaning |
|---|---|
| **High** | Security hole, data corruption risk, or blocking product gap |
| **Medium** | Important quality, DX, or product improvement |
| **Low** | Polish, cleanup, or nice-to-have |

Categories: **Security**, **Reliability**, **Data**, **Product/UX**, **Testing**, **DevOps/DX**, **Architecture**, **A11y**

---

## Priority summary

Highest leverage order:

1. ✅ Fix authorization (cancel / approve / reject / registration)
2. ✅ Move secrets out of source control and harden config
3. ✅ Add Mongo indexes and improve write/read consistency (indexes done; full transactional atomicity — H7 — still open)
4. ✅ Ship employee "my leave" UX (list, balance, cancel)
5. ✅ Add CI and tests that lock in the security fixes

**Milestone 4 (Product depth) is also now complete** — M2–M8 all done, see Medium priority below.

---

## High priority

### Security

| ID | Item | Status | Notes |
|---|---|---|---|
| H1 | **Enforce cancel ownership** | ✅ Done | `CancelLeaveRequestCommand` now carries `CallerId`; handler throws `ForbiddenActionException` (→403) unless `leaveRequest.EmployeeId == CallerId`. |
| H2 | **Scope manager approval to assigned reports** | ✅ Done | `ApproveLeaveByManagerCommandHandler` now loads the employee and requires `employee.ManagerId == request.ManagerId`. |
| H3 | **Scope reject by stage and actor** | ✅ Done | `RejectLeaveRequestCommand` carries `CallerRole`; handler branches on `leaveRequest.Status` — Manager stage requires the assigned manager, HR stage requires the Hr role. |
| H4 | **Close open privileged registration** | ✅ Done | `EmployeesController.Create` blocks anonymous Manager/HR registration once the system has any accounts, unless the caller is already authenticated as Hr. First-ever account is exempt (bootstrap). New `HrPanel` "New staff account" form lets HR create Manager/HR accounts post-bootstrap. |
| H5 | **Remove JWT secret from git** | ✅ Done | `appsettings.json` ships with an empty `Jwt:Secret`; `API.csproj` has a `UserSecretsId`; `Program.cs` throws a clear startup error with exact `dotnet user-secrets set` instructions if it's missing. |

### Reliability

| ID | Item | Status | Notes |
|---|---|---|---|
| H6 | Catch-all + logging in exception middleware | ✅ Done | `ExceptionHandlingMiddleware` now has a terminal `catch (Exception ex)` that logs via `ILogger` and returns a generic 500 body — no internals leaked to the client. |
| H7 | Atomicity across write model, read model, and balance | ⏸️ Deferred | Real MongoDB multi-document transactions require a replica set — the project's standalone MongoDB setup doesn't support them, and switching would be a risky, disruptive infra change for this project's scope. Revisit if/when deploying against a replica set; until then this is a known, accepted eventual-consistency tradeoff (see L7). |

### Data

| ID | Item | Status | Notes |
|---|---|---|---|
| H8 | Create Mongo indexes at startup | ✅ Done | `MongoDbContext.EnsureIndexesAsync()` creates a unique index on `employees.email`, a compound index on `leave_requests` (`employeeId`, `status`) for the overlap check, and two indexes on `pending_approvals_view` (`managerId`+`pendingStage`, and `pendingStage` alone). Called at startup in `Program.cs`, wrapped in try/catch so stale demo data with duplicate emails doesn't block the app from starting. |

### Product / UX

| ID | Item | Status | Notes |
|---|---|---|---|
| H9 | Employee "my requests" + cancel + balance | ✅ Done | New `GetMyLeaveHistoryQuery` (`GET /api/leave-requests/mine`) returns balance + request history. `EmployeePanel` now shows `MyRequestsList` alongside the request form, with a Cancel button on cancellable requests. |

### Testing & DevOps

| ID | Item | Status | Notes |
|---|---|---|---|
| H10 | Expand automated tests | ✅ Done | Added `Tests/Application/LeaveRequests/Commands/` — handler-level tests (mocked repositories via Moq) that specifically lock in the H1–H3 authorization fixes: ownership on cancel, manager-scoping on approve, stage+role-scoping on reject. Also added `Tests/Domain/EmployeeTests.cs`, `LeaveBalanceTests.cs`, `DateRangeTests.cs` (previously only `LeaveRequest` had coverage). |
| H11 | Add CI | ✅ Done | `.github/workflows/ci.yml` — runs `dotnet build` + `dotnet test` and `npm install` + `npm run build` on every push/PR to `main`, as two parallel jobs. |

---

## Medium priority

### Domain / product rules
M1 Working-day/holiday calendar ·
✅ M2 Leave-type balance rules (only Annual draws down the balance now;
Sick/Bereavement/Unpaid don't — `Cancel()`'s "was balance deducted" flag
was also fixed to account for type, not just status) ·
✅ M3 HR-managed entitlements (`PATCH /api/employees/{id}/entitlement`,
HR-only; registration no longer lets anyone set their own annual days;
new "Employee Directory" section in the HR panel) ·
✅ M4 Restrict cancel of past/already-taken leave (`Cancel()` now rejects
cancelling an Approved request whose start date has already passed) ·
✅ M5 Managers request leave in UI (Manager/HR panels now have a
collapsible "My own leave" section reusing `RequestLeaveForm` +
`MyRequestsList`) ·
✅ M6 Notifications (in-app, not email — new `notifications` collection,
populated by event handlers for "new request awaiting you",
"approved by manager", "approved by HR", "rejected"; a bell icon in the
header polls every 30s) ·
✅ M7 Audit trail (append-only `audit_log` collection, one row per domain
event; `GET /api/leave-requests/{id}/audit` scoped by role — HR sees
any, a Manager sees their reports', an Employee sees only their own;
expandable "History" per row in My Requests) ·
✅ M8 Team calendar ("who's out" per department, upcoming/current
Approved leave only — shown in Employee/Manager panels for their own
department, and in the HR panel with a department picker) ·
M9 Password reset + invite-only onboarding ·
M10 Admin user management

### Reliability / data
✅ M11 Optimistic concurrency on updates (added a `Version` field to
`AggregateRoot`; both repositories' `UpdateAsync` now filter by the
loaded version and throw `ConcurrencyException` → 409 on a lost-update race) ·
✅ M12 Pagination on pending lists (`GetPendingApprovalsQuery` takes
page/pageSize, returns `PagedResult<T>`; frontend has Previous/Next
controls) ·
✅ M13 Rate limiting on login (fixed window, 5/minute per client, via
ASP.NET Core's built-in rate limiter) ·
M14 Protect managers directory · M15 LeaveBalance.Deduct invariant ·
M16 Event handlers shouldn't silently no-op

### Architecture / code quality
M17 Extract domain-event dispatch helper · M18 Decouple Domain from MediatR ·
✅ M19 Wire `VITE_API_URL` (restored the env-based `BASE_URL`, with clear
"restart Vite after editing .env.local" instructions this time — the
earlier hardcoding was a workaround for hitting that exact gotcha) ·
✅ M20 Refresh `frontend/README.md` (rewritten for the current auth/role
flow instead of the removed `CreateEmployeeForm`)

### DevOps / DX
✅ M21 Docker Compose for full stack (`docker-compose.yml` + Dockerfiles
for API and frontend — additive, doesn't change the existing local dev
workflow) ·
✅ M22 Health checks + HTTPS redirection (`app.UseHttpsRedirection()` was
genuinely missing; `/health` endpoint added) ·
🟡 M23 Frontend ESLint/Prettier done; **TypeScript migration deliberately
NOT done** — converting every `.jsx` file carries real risk of breaking
the working app for comparatively low interview-prep value, so it's left
as a deliberate future step rather than rushed ·
✅ M24 EditorConfig / .NET analyzers (root `.editorconfig`;
`Directory.Build.props` enables analyzers for every C# project at once) ·
M25 Token storage (httpOnly cookies vs. localStorage)

### UX / a11y
✅ M26 Label rejection reason input (added a visually-hidden but real
`<label>` via `.sr-only`) · M27 Announce stamp/status to assistive tech

---

## Low priority

| ID | Item | Status | Notes |
|---|---|---|---|
| L1 | Remove unused role-picker CSS | ✅ Done | Leftover from the earlier click-a-role-card login design, replaced by the real login/register form — removed `.role-picker`/`.role-card`/`.role-detail`/`.layout-single`, kept `.login-shell .panel` (still used). |
| L2 | Configure DB name and JWT expiry via config consistently | ✅ Done | JWT expiry was already config-driven; DB name was hardcoded `"leavetrack"` in `Program.cs` — now reads `MongoDb:DatabaseName` from config (appsettings.json + docker-compose.yml both updated). |
| L3 | Stricter password policy | ✅ Done | Now requires an uppercase letter, a lowercase letter, and a digit, in addition to the existing 8-character minimum. No breach-check API — that's an external dependency this project doesn't need. |
| L4 | Prefer typed Mongo filters over string paths | ✅ Done | `"Period.StartDate"`/`"Period.EndDate"` string paths in `LeaveRequestRepository` replaced with typed `x => x.Period.StartDate` lambda filters, now that `DateRange` has an explicit `BsonClassMap`. **Test the overlap check and team calendar carefully after this change** — this project has hit real MongoDB driver quirks with nested-property filter translation before. |
| L5 | Dependabot for npm and NuGet | ✅ Done | `.github/dependabot.yml` — weekly, covers NuGet, npm (`/frontend`), and GitHub Actions. |
| L6 | Demo seed script | ✅ Done | `scripts/seed-demo-data.ps1` — registers HR → Manager → Employee in one command against a running API, so you don't have to click through registration after every database reset. |
| L7 | Document CQRS eventual-consistency failure modes | ✅ Done | New README section, written from the actual "ghost row" bug this project hit and fixed — not hypothetical. |
| L8 | Expand `.gitignore` for local secrets | ✅ Done | Added patterns for `appsettings.Development.json`, `secrets.json`, `*.pfx`, `.env*`. |
| L9 | Clearer duplicate-email error | ✅ Done | New `DuplicateEmailException` replaces the generic `InvalidOperationException` for this specific case — same 409, clearer intent in code. |
| L10 | Self-hosted fonts | ✅ Done | Swapped the Google Fonts CDN `<link>` for `@fontsource/*` npm packages — works offline, no visitor IPs sent to Google. Run `npm install` after pulling this change. |
| L11 | App-level error boundary | ✅ Done | New `ErrorBoundary` wraps `<App />` in `main.jsx` — a render error now shows a "Reload" screen instead of a blank white page. |
| L12 | Attachments (e.g. sick notes) | ⬜ Future scope | Not started — genuinely out of scope for this pass. |
| L13 | Multi-tenancy / org settings | ⬜ Future scope | Not started — genuinely out of scope for this pass. |
| L14 | Plan .NET / Vite major upgrades on a schedule | ⬜ Not actionable now | This is a process note (revisit periodically), not a code change — nothing to implement today. |

---

## Suggested milestones

### Milestone 1 — Harden (security + reliability)
H1–H6 ✅ done, H8 ✅ done, M14 open · Application authorization tests ✅ done · CI ✅ done (H10, H11) · H7 (full transactional atomicity) still open

### Milestone 2 — Employee experience
H9 ✅, M5 ✅, M19 ✅, M20 ✅, M26 ✅ — Milestone 2 complete. Working-day calendar (M1) still open if product requires accurate day counts.

### Milestone 3 — Operations
M11–M13 ✅, M21 ✅, M22 ✅, M24 ✅, M23 partial (lint/format done, TS migration deferred) —
Milestone 3 effectively complete except H7 (deferred, see above) and
M9/M10/L6 (seed + invite flow, not started).

### Milestone 4 — Product depth
M2–M4, M6–M8 ✅ all done. Optional L12–L13 (attachments, multi-tenancy) still future scope.

---

## Architecture reference

```mermaid
flowchart LR
  UI[React SPA] -->|JWT| API[ASP.NET Controllers]
  API --> App[MediatR Commands/Queries]
  App --> Dom[Domain Aggregates]
  App --> Write[(leave_requests / employees)]
  Dom -->|Domain Events| Handlers[Infra EventHandlers]
  Handlers --> Read[(pending_approvals_view)]
  Handlers --> Write
  App --> Read
```

---

*Generated from a full-repo review; H1–H6, H8–H11 applied in follow-up passes. Re-audit after Milestone 1's remaining item (H7) completes — several items change the threat model once fixed.*
