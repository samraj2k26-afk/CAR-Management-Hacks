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

## Available scripts

- `npm start` - run the Angular dev server
- `npm run build` - build the application
- `npm test` - run unit tests with Vitest

## Current scope

- Includes the CAR Portal sign-in UI.
- Includes a UI-only initiator dashboard that matches the supplied reference layout.
- Includes a UI-only owner dashboard that matches the supplied reference layout.
- Form validation is implemented for email and password.
- Authentication, role handling, backend CAR data, and final route integration still need confirmation.
