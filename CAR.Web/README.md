# CAR.Web

`CAR.Web` is the Angular 22 frontend for the CAR Portal.

## Prerequisites

- Node.js 26 or later
- npm 11 or later

## Development server

From this folder, run:

```bash
npm install
npm start
```

Then open `http://localhost:4200`.

## Routes

- `/sign-in` - current login page
- `/initiator-dashboard` - initiator dashboard preview using placeholder data
- `/owner-dashboard` - owner dashboard preview using placeholder data
- `/approver/dashboard` - approver verification queue
- `/approver/cars/:id/review` - CAR review route (review details are not yet implemented)

## Available scripts

- `npm start` - run the Angular dev server
- `npm run build` - build the application
- `npm test` - run unit tests with Vitest

## Approver dashboard API contract

The Angular dashboard requests `GET /api/dashboard` (base path configured in `src/environments/environment.ts`). The expected response is:

```json
{
  "summary": {
    "awaitingVerification": 4,
    "overdueReviews": 1,
    "closed": 26
  },
  "verificationQueue": [
    {
      "id": "CAR-2026-0021",
      "issueTitle": "Weld porosity",
      "priority": "High",
      "status": "Verification",
      "dueDate": "2026-02-03"
    }
  ]
}
```

The API includes a development-only `GET /api/dashboard` preview endpoint that returns the sample data above with `isPreview: true`; it is not connected to a database. Angular's development-server proxy forwards `/api/**` to `http://localhost:5021`, avoiding the SPA HTML response that otherwise caused JSON parse errors. Start the API with the `http` launch profile and restart `npm start` after changing proxy settings. In non-development environments the preview endpoint returns 404, allowing the Angular preview fallback. The review route displays the CAR ID until a real CAR review API/page is implemented.

## Current scope

- Includes the CAR Portal sign-in UI.
- Includes initiator, owner, and approver dashboard experiences.
- Form validation is implemented for email and password.
- Authentication and role authorization are not implemented in the existing application; dashboard routes are therefore not role-protected yet.
