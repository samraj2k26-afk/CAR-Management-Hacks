# CAR-Management-Hacks

CAR Management Hacks is a corrective action request (CAR) management solution with an ASP.NET Core backend and an Angular frontend shell maintained separately.

## Repository structure

- `CAR.Api` - ASP.NET API project
- `CAR.Application` - application services and use cases
- `CAR.Domain` - domain model
- `CAR.Infrastructure` - infrastructure and persistence
- `CAR.Web` - Angular workspace placeholder owned by a separate teammate

## Current implementation scope

The implemented slice in this repository currently focuses on API-only initiator functionality:

- local username/password sign-in with application-managed roles
- JWT-protected `/api/*` endpoints
- CAR draft creation for initiator-capable users
- draft update with optimistic concurrency handling
- draft to open transition (`T1`) with required field enforcement
- CAR list, detail, dashboard, and assignable-user lookup endpoints
- immutable audit entries for create, update, and open actions
- SQLite persistence with local seed users
- application-managed optimistic concurrency tokens for SQLite-backed entities
- health endpoint at `/health`

## Run the API

   ```powershell
	  cd C:\Users\dell\source\repos\CAR-Management-Hacks\CAR.Api
   dotnet run
   ```

The API starts on the URLs defined in `CAR.Api\Properties\launchSettings.json`, including `https://localhost:7113`.

When launched with the Visual Studio or `dotnet run --launch-profile https` profile, the browser opens directly to Swagger at `https://localhost:7113/swagger`.

## Seeded local users

- `initiator@car.local` / `Pass@word1`
- `owner@car.local` / `Pass@word1`
- `approver@car.local` / `Pass@word1`

## Manual API test flow

1. **Login**

   ```powershell
	  curl.exe -k -X POST https://localhost:7113/auth/login -H "Content-Type: application/json" -d "{\"email\":\"initiator@car.local\",\"password\":\"Pass@word1\"}"
   ```

   Copy the returned `accessToken`.

2. **Create a draft CAR**

   ```powershell
   curl.exe -k -X POST https://localhost:7113/api/cars -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d "{\"title\":\"Brake issue\",\"description\":\"Brake torque drift detected\",\"source\":\"ProductionIssue\",\"severity\":\"High\",\"plant\":\"Plant-A\",\"line\":\"Line-1\",\"partNumber\":\"PN-1001\",\"dueDate\":\"2026-12-10\",\"ownerId\":\"<owner-guid>\",\"approverId\":\"<approver-guid>\"}"
   ```

   First get owner and approver ids from step 3.

3. **List assignable users**

   ```powershell
   curl.exe -k https://localhost:7113/api/cars/assignable-users -H "Authorization: Bearer <token>"
   ```

4. **List CARs**

   ```powershell
   curl.exe -k "https://localhost:7113/api/cars?status=Draft" -H "Authorization: Bearer <token>"
   ```

5. **Get CAR detail**

   ```powershell
   curl.exe -k https://localhost:7113/api/cars/<car-id> -H "Authorization: Bearer <token>"
   ```

6. **Update draft**

   Use the `rowVersion` returned by the detail endpoint:

   ```powershell
   curl.exe -k -X PUT https://localhost:7113/api/cars/<car-id>/draft -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d "{\"title\":\"Brake issue updated\",\"description\":\"Brake torque drift confirmed\",\"source\":\"ProductionIssue\",\"severity\":\"High\",\"plant\":\"Plant-A\",\"line\":\"Line-1\",\"partNumber\":\"PN-1001\",\"dueDate\":\"2026-12-12\",\"ownerId\":\"<owner-guid>\",\"approverId\":\"<approver-guid>\",\"rowVersion\":\"<row-version>\"}"
   ```

7. **Open draft**

   ```powershell
   curl.exe -k -X POST https://localhost:7113/api/cars/<car-id>/open -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d "{\"rowVersion\":\"<row-version>\"}"
   ```

8. **Dashboard**

   ```powershell
   curl.exe -k https://localhost:7113/api/cars/dashboard -H "Authorization: Bearer <token>"
   ```

9. **Health**

   ```powershell
   curl.exe -k https://localhost:7113/health
   ```

## Negative tests to verify current services

- Call any `/api/cars` endpoint without a token and confirm `401`.
- Login with a bad password and confirm `403`.
- Try creating a draft with an invalid `severity` or past `dueDate` and confirm `400`.
- Try updating with an old `rowVersion` and confirm `409`.
- Try opening the same CAR twice and confirm the second call is rejected.
