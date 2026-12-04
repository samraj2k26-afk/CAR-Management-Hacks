# CAR Management API

ASP.NET Core 10 API for the CAR application. EF Core Code First is the source
of truth for the SQL Server schema. The API does not apply migrations at
startup.

The Angular frontend is in [`CAR.Web`](./CAR.Web/README.md) within this repository.

## Local database

Development defaults to the `localhost` SQL Server instance (`CARManagement`)
using Windows authentication. Override `ConnectionStrings__CarDatabase` for a
different local SQL Server instance. Keep credentials in user secrets or
environment variables, not source control.

From `CoreRepo`, create and apply the initial migration:

```powershell
dotnet ef migrations add InitialCreate --project .\CAR.Infrastructure\CAR.Infrastructure.csproj --startup-project .\CAR.Api\CAR.Api.csproj --context CarDbContext
dotnet ef database update --project .\CAR.Infrastructure\CAR.Infrastructure.csproj --startup-project .\CAR.Api\CAR.Api.csproj --context CarDbContext
```

Run the API:

```powershell
dotnet run --project .\CAR.Api\CAR.Api.csproj
```

The development OpenAPI document is available at `/openapi/v1.json`.

## Authentication and API

Local ASP.NET Core Identity registration and sign-in endpoints are mapped
anonymously under `/auth`. New accounts do not receive CAR roles automatically.
Role grants must be provisioned through an authorized administrator or the
local test-data SQL script; the API does not expose self-service role assignment.

Protected CAR endpoints include:

- `GET/POST /api/cars`
- `GET/PUT /api/cars/{id}`
- `POST /api/cars/{id}/transitions`
- `POST /api/cars/{id}/reassign-owner`
- `GET /api/cars/{id}/history`
- `GET /api/dashboard`
- `GET /api/reference/plants`
- `GET /api/reference/lines?plantId={id}`
- `GET /api/reference/sources`
- `GET /api/reference/severities`

The first API slice does not yet include attachment upload/download or
notification delivery endpoints.

## Test the CAR workflow with Postman

The Postman files are in [`postman`](./postman/):

- `CAR-API.postman_collection.json`
- `CAR-Local.postman_environment.json`

For a fresh local database:

1. Start the API with the HTTPS launch profile and trust the local development
   certificate if Postman does not trust it:

   ```powershell
   dotnet dev-certs https --trust
   dotnet run --project .\CAR.Api\CAR.Api.csproj --launch-profile https
   ```

2. Import both Postman files, set a local password that meets the Identity
   policy (12+ characters with uppercase, lowercase, digit, and symbol), and
   run the five account-registration requests once. The sample accounts use
   synthetic `@acme.test` addresses.
3. In SSMS, connect to the **localhost** SQL Server instance and run
   [`PostmanTestData.sql`](../DB_Repo/Scripts/PostmanTestData.sql) against
   `CARManagement`. Set `@PlantTimeZoneId` to the SQL Server time-zone ID for
   the synthetic plants before execution. The script seeds the source,
   severity, plant, and line lookups, and grants the test roles. It does not
   create accounts or password hashes.
4. Copy the owner, second-owner, and approver user IDs from the script's final
   result set into the Postman environment. Log in as the initiator, both
   owners, and approver after the SQL role grants so each token contains the
   updated roles.
5. Run the requests under **03 - CAR lifecycle** in order. The collection
   verifies anonymous denial and stale-write handling, creates and opens a
   Draft, exercises owner reassignment and the former-owner authorization
   check, progresses through rejection/rework and closure, then tests
   cancellation, newest-first history, filtered search and sort validation,
   and dashboard counts.

The SQL script is local test setup only. Run it only against `localhost` and
the `CARManagement` development database. The collection does not cover
attachments or email/Teams delivery.
