# CAR-Management-Hacks

CAR Management Hacks is a corrective action request (CAR) management solution with an ASP.NET backend and an Angular frontend.

## Repository structure

- `CAR.Api` - ASP.NET API project
- `CAR.Application` - application services and use cases
- `CAR.Domain` - domain model
- `CAR.Infrastructure` - infrastructure and persistence
- `CAR.Web` - Angular 22 frontend for the CAR Portal sign-in and initiator dashboard preview

## Run the frontend application

1. Open a terminal.
2. Go to the frontend folder:

   ```powershell
   cd C:\Users\Hackathon\source\repos\CAR-Management-Hacks\CAR.Web
   ```

3. Install dependencies if this is your first run:

   ```powershell
   npm install
   ```

4. Start the Angular development server:

   ```powershell
   npm start
   ```

5. Open `http://localhost:4200` in your browser.

### Available frontend routes

- `/sign-in` - sign-in screen
- `/initiator-dashboard` - UI-only initiator dashboard preview with clearly marked placeholder data

## Frontend scripts

Run these commands from `CAR.Web`:

- `npm start` - start the local development server
- `npm run build` - create a production build
- `npm test` - run unit tests

## Notes

- The current frontend provides the CAR Portal sign-in screen and an initiator dashboard preview.
- Authentication, role enforcement, and dashboard data are not connected to the backend yet.
- The dashboard currently uses clearly labeled placeholder data until the real API contract and Create CAR route are confirmed.
