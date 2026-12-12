# ProtectYou Claims Workbench

A fullstack claims workbench for adjusters: manage a caseload, review claims,
move claims through a controlled workflow, attach documents, record payments,
message partner repairers and see outstanding liability exposure.

**Stack:** C# / .NET 9 Web API, Angular 19, JSON-file storage, xUnit.

## Run locally
The database location can be overridden with the `Database:Path` setting (for example the
environment variable `Database__Path`). The API tests use this to run against a temporary file.

Prerequisites: .NET 9 SDK, Node.js 20+ (18.19+ or 22 also work), Angular CLI 19
(`npm install -g @angular/cli@19`). Chrome is needed only for the frontend tests.

```bash
# Terminal 1: API  ->  http://localhost:5080  (Swagger at /swagger)
dotnet run --project src/ClaimsWorkbench.Api --launch-profile http

# Terminal 2: UI   ->  http://localhost:4200
cd frontend
npm install
ng serve
```

Tests:

```bash
dotnet test                                              # backend
cd frontend
ng test --watch=false --browsers=ChromeHeadless          # frontend
```

The API creates `src/ClaimsWorkbench.Api/App_Data/claims-db.json` with three
seed claims on first start. To reset, stop the API and delete that file.

### Frontend navigation and adjusters

Open `http://localhost:4200/` (use `localhost` so the frontend origin matches
the API's CORS configuration).

- Start a claim from **New claim** in the top navigation or **+ New claim** on
  the caseload page. The direct route is `http://localhost:4200/claims/new`.
- Choose the current adjuster from the top-navigation dropdown. The new-claim
  form has a matching **Assign to adjuster** dropdown and defaults to the current
  selection.
- The current demo choices are **Priya** and **Arjun**, defined in
  [`session.service.ts`](frontend/src/app/session.service.ts). They are stored
  in browser local storage; this is not authentication or a live staff directory.
  Update the list or connect an authoritative adjuster service before using real
  staff data.

If these controls are missing, stop and restart `ng serve` from the `frontend`
directory and hard-refresh the page. For a deployed frontend, rebuild and
redeploy the current source.

## Architecture

```
Angular UI  ->  ASP.NET Core Web API  ->  ClaimService  ->  IClaimRepository -> JSON file
 (screens)      (controllers, DTOs,        (all business     (swappable)
                 error mapping)             rules)
```

- **Core** (`ClaimsWorkbench.Core`): domain, rules, repository. No web code.
- **Api** (`ClaimsWorkbench.Api`): thin controllers, DTO contract, error mapping.
- **frontend**: Angular app. All HTTP goes through one typed service.

### Domain
Claim, Policy, claimant (fields on the claim), ClaimEvent (timeline),
ClaimDocument, RepairerMessage.

Lifecycle: `Submitted -> UnderReview -> Approved -> Settled -> Closed`,
with `UnderReview -> Rejected -> Closed`.

### Key rules (enforced in `ClaimService`, not in the UI)
- Only legal status transitions are allowed (one table in `ClaimWorkflow`).
- A claim cannot be approved without at least one document.
- Payments only on Approved claims and never above the outstanding amount.
- A claim cannot be settled until the payable amount is fully paid.
- **Exposure** = min(estimate, policy limit) - paid, for open claims only.

**Assumption to confirm with the business:** exposure is capped at the policy limit,
because the insurer cannot owe more than the policy covers. Claims whose estimate
exceeds the limit are flagged in the UI. If finance wants gross exposure instead,
it is a one-line change in `Claim.PayableAmount` plus its tests.

### API contract (summary)
| Method | Path | Purpose |
|---|---|---|
| GET | /api/claims?status=&adjuster= | Caseload, open claims first, highest exposure first |
| GET | /api/claims/{id} | Detail, including `allowedNextStatuses` |
| POST | /api/claims | Create |
| POST | /api/claims/{id}/status | Change status |
| POST | /api/claims/{id}/documents | Attach document |
| POST | /api/claims/{id}/payments | Record payment |
| POST | /api/claims/{id}/messages | Message a repairer |
| GET | /api/exposure | Exposure by market and adjuster |
| GET | /api/policies | Policies for the new-claim form |

Errors use ProblemDetails: 400 business rule, 404 not found,
409 stale data, 500 unexpected (details not leaked).

## Key design decisions

| Decision | Chosen | Alternative considered | Why |
|---|---|---|---|
| Backend | C# / .NET 9, controllers | Java / Spring Boot | Strong typing end to end, and the business rules live in a plain class library that is easy to unit test without HTTP. Both stacks would have worked. |
| Frontend | Angular 19 | React | Opinionated structure and strong typing suit a long-lived internal tool maintained by several teams. Cost: more boilerplate. |
| Storage | JSON file, atomic write | SQLite / SQL Server | Zero setup so reviewers can run it instantly. Behind `IClaimRepository`, so swapping is one class. |
| Concurrency | Optimistic `Version` check | Locks / last write wins | Adjusters rarely edit the same claim; cheap and prevents silent overwrites. |
| Workflow rules | Backend only; API returns `allowedNextStatuses` | Duplicate rules in UI | One source of truth; the UI renders only valid buttons. |
| State management | Angular signals, per-page state | NgRx | Small app, pages are independent; a store would be ceremony. |
| Repairer messaging | Async, 2s timeout, failure stored on claim | Fail the whole request | A flaky partner must never block or corrupt claim handling. |
| Money | `decimal` | `double` | No rounding errors. |

## Sync vs async
- **Synchronous:** create, status change, documents, payments. Each must
  fully succeed or fail so the claim is never half-updated.
- **Asynchronous:** messaging a repairer (external, slow, can fail).
  Delivery result is stored (`Sent` / `Failed`) and can be retried from the UI.

## Failure handling
- **Partial writes:** the database file is written to a temp file and swapped in atomically.
- **Stale data:** every save checks the claim `Version`, and a mismatch returns 409.
  The API reads the version itself on each request, so this protects against races
  within a request. The browser does not send its own version yet (see gap 2).
- **Slow / failing partner:** timeout, failure recorded, Retry button.
- **API down:** the UI shows a clear message with Retry and keeps old data visible.
- **Freshness:** screens show "last refreshed" and have a Refresh button.

## Testing
`dotnet test` runs 93 backend tests, in layers:

| Layer | What it covers |
|---|---|
| Domain | Money maths, open/closed rules, the exact set of legal status transitions |
| Repository | Seeding, persistence, optimistic-concurrency versioning, atomic writes, thread safety |
| Service | Every business rule and error path, timeline events, exposure, async failure and timeout |
| API | In-memory HTTP: status codes, JSON shape, full claim lifecycle, failed partner call |

Each test uses its own temporary database file. The API tests replace the repairer partner
with one that is always down, so results are deterministic.

Frontend: 4 tests cover the error-message mapping that every screen relies on.

Not covered: concurrent edits over HTTP (the API does not yet accept a claim version, so a 409
cannot be triggered from a client), component tests for the Angular screens, and end-to-end
browser tests.

## Known gaps and what I would do next
Ordered by priority:
1. **Real database** (SQL Server/PostgreSQL + EF Core). The file store only locks within one process.
2. **Browser does not send the claim `Version`.** The server re-validates every rule so stale screens cannot cause bad writes, but the adjuster is not warned that a claim changed since they opened it. Fix: send the version (e.g. `If-Match`) and show a conflict dialog.
3. **No authentication.** The adjuster is chosen from a fixed dropdown, not a real login. Needs real identity, per-role permissions, and adjusters loaded from a directory rather than a hard-coded list.
4. **Failed messages are retried manually.** Use an outbox table with a background worker and backoff.
5. **Documents are metadata only.** Needs real file upload and storage.
6. **Single currency.** Six markets need per-currency exposure and conversion.
7. **Thin frontend test coverage.** Only the error-message mapping is tested on the frontend; there are no component or end-to-end tests.
8. **No live updates.** Add polling or SignalR for caseload changes.
9. **Audit trail has no user.** Events should record who did what.