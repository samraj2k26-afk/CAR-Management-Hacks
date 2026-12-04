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

Local ASP.NET Core Identity endpoints are mapped under `/auth`. New accounts
do not receive CAR roles automatically. Role grants must be provisioned through
the approved administrator/bootstrap process; the API does not expose
self-service role assignment.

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
