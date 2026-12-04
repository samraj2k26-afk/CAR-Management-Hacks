# CAR – Corrective Action Requests (local MVP)

.NET 10 minimal API + EF Core 10 + SQL Server (localhost) + JWT sign-in + Angular 20. Runs on a developer machine only. Synthetic data only.

```
Car.slnx
src/Car.Domain   workflow state machine, file rules, notification rules (no framework dependencies)
src/Car.Api      endpoints, EF Core, JWT auth, audit, attachments, outbox, reminder job, CLI commands
tests/Car.Tests  workflow, attachment, notification-rule and endpoint-security tests
client/          Angular 20 UI (builds into src/Car.Api/wwwroot)
docs/decisions   requirement interpretations and stack choices
```

## Prerequisites
.NET 10 SDK, Node.js 22 LTS, SQL Server (Developer/Express or a Docker container) bound to localhost, `dotnet-ef` tool (`dotnet tool install -g dotnet-ef`), and a trusted dev certificate (`dotnet dev-certs https --trust`).

## One-time setup
```bash
# 1. Secrets – never committed. JWT key must be 32+ random characters.
dotnet user-secrets set "Jwt:Key" "<32+ random characters>" --project src/Car.Api
dotnet user-secrets set "Bootstrap:DemoPassword" "<12+ character demo password>" --project src/Car.Api
# Only if SQL Server needs a login (e.g. Docker):
dotnet user-secrets set "ConnectionStrings:Car" "Server=localhost,1433;Database=CarDb;User Id=sa;Password=<pw>;TrustServerCertificate=True" --project src/Car.Api

# 2. Create the first migration ONCE (migration files are not included) and apply it explicitly
dotnet ef migrations add Initial --project src/Car.Api
dotnet run --project src/Car.Api -- migrate        # or: dotnet ef database update --project src/Car.Api

# 3. Demo users: initiator, owner, owner2, approver  (all use the demo password; emails @acme.test)
dotnet run --project src/Car.Api -- bootstrap-users

# 4. Seed data (optional, repeatable, never overwrites, sends no notifications)
dotnet run --project src/Car.Api -- seed-import data/car-seed.csv

# 5. Build the UI into wwwroot
cd client && npm install && npm run build && cd ..
```
If you use the default Windows integrated-auth connection string you do not need to set `ConnectionStrings:Car`.

## Run
```bash
dotnet run --project src/Car.Api          # https://localhost:7001
```
Sign in as `initiator`, `owner` or `approver`. Health: `/health` and `/health/ready`. OpenAPI (needs a token): `/openapi/v1.json`.
UI development with live reload: run the API as above, then `cd client && npm start` (https://localhost:4200, proxied to the API).

## Tests
```bash
dotnet test
```
Domain tests cover every allowed and forbidden transition, wrong roles, missing fields, the due-date boundary, attachment size/type/content rules, notification recipients, the no-long-text rule and the non-production redirect. `EndpointSecurityTests` fails if any `/api/*` endpoint is anonymous. No test sends a real message.

## Behaviour notes
- **Roles:** `Car.Initiator < Car.Owner < Car.Approver`, stored as rows in `UserRoleAssignments`. A user may hold multiple distinct roles; `(UserId, Role)` is the primary key, preventing duplicate assignments. Existing comma-separated `Users.Roles` values are preserved when the role-assignment migration is applied. A user with no role gets 403 on every `/api/v1` route. There is no self-service role grant; use `bootstrap-users` or edit the database.
- **Workflow:** one table in `Workflow.cs` drives both the API and the UI (`allowedActions`, `editableFields` are returned by the server).
- **Concurrency:** every write carries the CAR `rowVersion`; a stale copy gets 409 "reload".
- **Audit:** history rows are written in the same `SaveChanges` as the change; `CarDb` throws if code tries to update or delete one. For defence in depth, also deny UPDATE/DELETE on `dbo.CarHistory` to the app's SQL login.
- **Attachments:** 25 MB, 20 files, extension and content-signature checks, GUID storage names, download only via the API with `nosniff`, soft delete, read-only once Closed/Cancelled.
- **Notifications:** written to the outbox in the same transaction; a background dispatcher retries with back-off (8 attempts). Outside Production all email is redirected to `Notifications:RedirectEmail` (fails closed if unset). Sends currently go to the log (see decision 0002).
- **Reminders:** run every 15 minutes after 07:00 plant time while the app is running; dedup keys make them idempotent. Approvers can trigger them from the dashboard (non-production).
- **Seed CSV:** the importer expects a header row with these columns (case/spacing ignored): `Number, Title, Description, Source, Severity, Plant, Line, PartNumber, Status, Initiator, Owner, Approver, DueDate, CreatedAt, ClosedAt, ContainmentAction, RootCause, CorrectiveActionPlan, VerificationNotes`. Adjust `Cli.SeedImport` if your file differs. Unknown aliases such as `owner-1@acme.test` become placeholder users that cannot sign in.

## Known gaps
Not compiled or run by the author of this scaffold; expect a few fixes on first build. Not implemented: real ACS/Teams senders, Application Insights wiring, Idempotency-Key header, audit export (FR-23), EF migration files, UI tests.
