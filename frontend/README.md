# LeaveTrack frontend

Plain Vite + React, no extra UI libraries — talks to the LeaveTrack API
over plain `fetch`, with JWT bearer auth attached automatically once
you're signed in.

## Run it

```bash
npm install
npm run dev
```

Opens on http://localhost:5173.

## Point it at your API

The backend's port changes every time Visual Studio starts it (unless you
add a `launchSettings.json` profile pinning one). Check the URL Swagger
opens in — e.g. `https://localhost:65087` — then copy
`.env.local.example` to `.env.local` and set `VITE_API_URL` to
`https://localhost:<port>/api`.

**Vite only reads `.env.local` at startup** — if you create or edit it
while `npm run dev` is already running, stop it (Ctrl+C) and start it
again, or the app keeps using the old value.

## CORS note

The backend's `Program.cs` reads an allowed origin from configuration
(`FrontendUrl`, defaulting to `http://localhost:5173`) — if you change the
Vite dev server's port, update that too or the browser will block requests.

## Signing in

There's no seed data — the first-ever account in a fresh system must be
registered as **HR** (a one-time bootstrap exception in the backend).
From there:

1. Register as **HR** ("New account" tab).
2. Signed-in HR can create Manager accounts from the HR panel's
   "New staff account" form (self-registering as Manager/HR is blocked
   once the system already has accounts).
3. Employees self-register freely at any time, picking their department
   and an existing manager from a dropdown.

See the root `README.md` for the full picture (API endpoints, backend
setup, architecture notes).

## What's here

- `src/components/LoginScreen.jsx` — sign in / new-account toggle
- `src/components/RegisterForm.jsx` — self-registration (role, department,
  manager picker for Employees)
- `src/components/CreateStaffForm.jsx` — HR-only, creates Manager/HR
  accounts after bootstrap
- `src/components/EmployeePanel.jsx` / `ManagerPanel.jsx` / `HrPanel.jsx` —
  what each role sees after signing in
- `src/components/RequestLeaveForm.jsx` — the command side; surfaces
  domain invariant violations (insufficient balance, overlapping dates)
  as readable errors. Available to every role — managers and HR take
  leave too.
- `src/components/MyRequestsList.jsx` — an employee's own request history
  and current balance, with cancel where applicable
- `src/components/PendingApprovalsList.jsx` — the query side; reads
  straight from `pending_approvals_view`, scoped server-side to whoever's
  signed in, with Approve/Reject actions
- `src/api/leaveRequestsApi.js` — fetch wrapper; attaches the bearer token
  from `localStorage` automatically once signed in
