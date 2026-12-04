# CAR-Management-Hacks

CAR Management Hacks is a local ASP.NET Core backend for Corrective Action Request (CAR) management. The Angular UI is owned by a separate teammate, so this repository currently focuses on API-only delivery.

## Repository structure

- `CAR.Api` - ASP.NET Core API host
- `CAR.Application` - application services, DTOs, and use cases
- `CAR.Domain` - domain entities and enums
- `CAR.Infrastructure` - EF Core, auth, persistence, and supporting infrastructure
- `CAR.Web` - teammate-owned Angular shell placeholder

## Current implemented backend scope

This repository currently includes:

- local username/password sign-in with application-managed roles
- JWT-protected `/api/*` endpoints
- admin APIs to create users, update roles, and activate/deactivate users
- initiator workflow slice:
  - create draft CAR
  - update draft CAR
  - open draft CAR (`Draft -> Open`)
- CAR list, detail, dashboard, assignable-user lookup, and metadata endpoints
- immutable audit entries for create, update, and open actions
- SQLite persistence
- config-driven bootstrap users instead of hardcoded users in code
- optimistic concurrency via `rowVersion`
- Swagger UI and `/health`

## Run the API

```powershell
cd C:\Users\dell\source\repos\CAR-Management-Hacks\CAR.Api
dotnet run --launch-profile https
```

Default URLs from `CAR.Api\Properties\launchSettings.json`:

- Swagger UI: `https://localhost:7113/swagger`
- API base URL: `https://localhost:7113`
- Health: `https://localhost:7113/health`

## Bootstrap users

Bootstrap users are configured in `CAR.Api\appsettings.json`.

Default local users:

- `admin@car.local` / `Pass@word1`
- `initiator@car.local` / `Pass@word1`
- `owner@car.local` / `Pass@word1`
- `approver@car.local` / `Pass@word1`

> Bootstrap seeding is additive. If a configured user already exists in the database, the initializer will not overwrite that user.

## Dynamic testing flow in Postman

Create a Postman environment with these variables:

- `baseUrl` = `https://localhost:7113`
- `adminToken`
- `initiatorToken`
- `ownerId`
- `approverId`
- `carId`
- `rowVersion`
- `newUserId`

### 1. Admin login

**POST** `{{baseUrl}}/auth/login`

```json
{
  "email": "admin@car.local",
  "password": "Pass@word1"
}
```

Copy `accessToken` to `adminToken`.

### 2. List users

**GET** `{{baseUrl}}/api/admin/users`

Header:

```text
Authorization: Bearer {{adminToken}}
```

Use this response to capture the current `ownerId` and `approverId` dynamically.

### 3. Create a new user dynamically

**POST** `{{baseUrl}}/api/admin/users`

Header:

```text
Authorization: Bearer {{adminToken}}
Content-Type: application/json
```

Example payload:

```json
{
  "email": "qe1@car.local",
  "displayName": "Quinn Engineer",
  "password": "Pass@word1",
  "roles": ["Car.Initiator"]
}
```

Save the returned `id` as `newUserId` if you want to continue testing admin APIs.

### 4. Update roles for a user

**PUT** `{{baseUrl}}/api/admin/users/{{newUserId}}/roles`

```json
{
  "roles": ["Car.Initiator", "Car.Owner"]
}
```

### 5. Activate or deactivate a user

**PUT** `{{baseUrl}}/api/admin/users/{{newUserId}}/status`

```json
{
  "isActive": true
}
```

### 6. Initiator login

**POST** `{{baseUrl}}/auth/login`

```json
{
  "email": "initiator@car.local",
  "password": "Pass@word1"
}
```

Copy `accessToken` to `initiatorToken`.

### 7. Get metadata for dynamic dropdown values

**GET** `{{baseUrl}}/api/cars/metadata`

Header:

```text
Authorization: Bearer {{initiatorToken}}
```

This returns valid:

- `statuses`
- `severities`
- `sources`
- `minimumDueDate`

### 8. Get assignable users dynamically

**GET** `{{baseUrl}}/api/cars/assignable-users`

Header:

```text
Authorization: Bearer {{initiatorToken}}
```

This returns active users that can be assigned as owner or approver. Capture the correct ids from here.

### 9. Create a draft CAR

**POST** `{{baseUrl}}/api/cars`

Header:

```text
Authorization: Bearer {{initiatorToken}}
Content-Type: application/json
```

Example payload:

```json
{
  "title": "Brake torque drift",
  "description": "Torque drift detected during line validation.",
  "source": "ProductionIssue",
  "severity": "High",
  "plant": "Plant-A",
  "line": "Line-1",
  "partNumber": "PN-1001",
  "dueDate": "2026-12-10",
  "ownerId": "{{ownerId}}",
  "approverId": "{{approverId}}"
}
```

Save the returned `id` as `carId` and `rowVersion` as `rowVersion`.

### 10. List CARs

**GET** `{{baseUrl}}/api/cars?status=Draft`

Header:

```text
Authorization: Bearer {{initiatorToken}}
```

Optional query params:

- `search`
- `status`
- `severity`
- `plant`
- `overdueOnly=true`

### 11. Get CAR detail

**GET** `{{baseUrl}}/api/cars/{{carId}}`

Header:

```text
Authorization: Bearer {{initiatorToken}}
```

Copy the latest `rowVersion` each time before update/open operations.

### 12. Update draft CAR

**PUT** `{{baseUrl}}/api/cars/{{carId}}/draft`

```json
{
  "title": "Brake torque drift - confirmed",
  "description": "Torque drift confirmed after repeat inspection.",
  "source": "ProductionIssue",
  "severity": "High",
  "plant": "Plant-A",
  "line": "Line-1",
  "partNumber": "PN-1001",
  "dueDate": "2026-12-12",
  "ownerId": "{{ownerId}}",
  "approverId": "{{approverId}}",
  "rowVersion": "{{rowVersion}}"
}
```

Save the new `rowVersion` from the response.

### 13. Open the draft CAR

**POST** `{{baseUrl}}/api/cars/{{carId}}/open`

```json
{
  "rowVersion": "{{rowVersion}}"
}
```

### 14. Dashboard

**GET** `{{baseUrl}}/api/cars/dashboard`

Header:

```text
Authorization: Bearer {{initiatorToken}}
```

### 15. Health

**GET** `{{baseUrl}}/health`

No auth header required.

## Negative tests

Use these to verify important service behavior:

1. Call any `/api/cars` or `/api/admin/users` endpoint without a token -> expect `401`.
2. Login with invalid password -> expect `403`.
3. Try to create a CAR with an invalid `source` or `severity` -> expect `400`.
4. Try to create a CAR with `dueDate` earlier than today -> expect `400`.
5. Try to update a draft using an old `rowVersion` -> expect `409`.
6. Try to call admin endpoints with a non-admin token -> expect `403`.
7. Try to create a user with duplicate email -> expect `400`.
8. Try to deactivate your own admin account -> expect `400`.

## Validation notes

- CAR `source` must match one of the metadata values.
- CAR `severity` must match one of the metadata values.
- `ownerId` must belong to an active user with `Car.Owner` or `Car.Approver`.
- `approverId` must belong to an active user with `Car.Approver`.
- `rowVersion` is required for draft update and open operations.
- Admin role alone does not grant CAR business access.

## Build verification

The API project can be validated with:

```powershell
dotnet build C:\Users\dell\source\repos\CAR-Management-Hacks\CAR.Api\CAR.Api.csproj
```
