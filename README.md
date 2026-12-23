# EventFlow

**Your university. Your events. Your community.**

EventFlow is a university event discovery platform with a university-admin approval
workflow, built **strictly on .NET** with a **Supabase (PostgreSQL)** database.

```
0. Super admin registers a university
   → admin credentials (email + password) are allotted, shown once
   (a university can also request to join from the login screen —
    "Register your university" → super admin approves under Uni Requests)
1. Student creates an account      → name, university email, reg number, password
2. System checks the email domain  → student@au.edu.pk  ⇒  Air University
3. Account goes into Pending       → "waiting for university admin approval"
4. University admin sees the request in Access Requests
   (or enrolls students directly — they start as Approved)
5. Admin approves or rejects       → student gets access (or a clear reason)
```

## Architecture

| Project | Tech | Role |
| --- | --- | --- |
| `EventFlow.Api` | ASP.NET Core 10, EF Core, Npgsql | JSON API + serves the web client from `wwwroot` |
| `EventFlow.Mobile` | .NET MAUI | Android / iOS student & admin app |
| `EventFlow.Api/wwwroot` | HTML / CSS / JS | Responsive web client (same API, no build step) |
| Database | **Supabase** (managed PostgreSQL) | Users, universities, events, registrations |

Everything that runs on a server is .NET. There is no Node.js, no other backend.

## Run the API against Supabase

1. Create a project at [supabase.com](https://supabase.com) and copy the
   **connection string** (Dashboard → Connect → Connection string → URI, or
   use the Npgsql form below).
2. Set it in `EventFlow.Api/appsettings.json`, or better, via an environment
   variable so the secret never sits in a file:

```bash
cd EventFlow.Api
export ConnectionStrings__Db="Host=db.YOUR-REF.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=YOUR-PASSWORD;SSL Mode=Require"
dotnet run
```

Using the transaction pooler instead (recommended for hosting):

```
Host=aws-0-xxxx.pooler.supabase.co;Port=6543;Database=postgres;Username=postgres.YOUR-REF;Password=YOUR-PASSWORD;SSL Mode=Require
```

> If the first start fails on TLS, add `Trust Server Certificate=true`.
> If migrations fail through the pooler, run the first start with the direct
  connection (port 5432), then switch back.

3. On first start the app runs `db.Database.Migrate()` — it creates every table
   in Supabase, seeds the departments, three demo universities, six demo events,
   one pending demo student, and the super admin (from `appsettings.json`).
4. Open <http://localhost:5080> — the web client is served by ASP.NET Core.

Requires the **.NET 10 SDK**. The MAUI app additionally needs the MAUI workload
(`dotnet workload install maui`).

### Demo accounts

| Role | Email | Password |
| --- | --- | --- |
| Super admin | `super@eventflow.local` | `ChangeMe123!` |
| University admin | `admin@au.edu.pk` | `Organizer123` |
| Pending student (pre-seeded) | `ayesha@au.edu.pk` | `Student123!` |

Students can also sign up with any `@au.edu.pk`, `@nust.edu.pk` or `@lums.edu.pk`
address.

### Try the whole flow

**Phase A — super admin allots a university admin**

1. Log in as `super@eventflow.local` / `ChangeMe123!` → **Universities** →
   **New** (name + student email domain). Pending self-registrations wait
   under **Uni Requests**, every account is listed under **Users**.
2. The university is created and its **admin credentials are allotted** —
   email and password shown once with copy buttons (no mail server in the
   project; the credentials are handed over on screen).
3. Log out, log in as that allotted admin → **Students** → **Enroll student**
   (starts as *Approved*, credentials shown after enrolling), or review
   signups under **Access Requests**.
   Lost the credentials? Every university card has an **Allot admin** button.

**Phase B — student self-signup with approval**

1. Open the app → **Create an account**.
2. Step 1 — name, `someone@au.edu.pk`, registration number, password.
3. Step 2 — the university is detected from the domain; pick department and
   program → **Submit registration request**.
4. You land on the **pending screen** with the three-step progress indicator.
5. In a second window log in as the university admin → **Access Requests** →
   **Approve** (or **Reject** with a reason).
6. Back on the pending screen press **Check status** (it also polls every 6 s),
   then log in — the student home dashboard appears.

## API surface for the approval flow

| Method | Route | Purpose |
| --- | --- | --- |
| `GET` | `/api/auth/lookup?email=` | Screen 2 — identify the university from the domain |
| `POST` | `/api/auth/signup` | Creates the student in `Pending` status |
| `POST` | `/api/auth/login` | Returns `status: "Pending"` instead of a token |
| `POST` | `/api/auth/status` | The pending screen polls this |
| `GET` | `/api/admin/requests` | Access Requests list |
| `POST` | `/api/admin/requests/{id}/approve` | Approve |
| `POST` | `/api/admin/requests/{id}/reject` | Reject, with a reason |
| `GET` | `/api/admin/students` | All students with status |
| `POST` | `/api/admin/students` | Admin enrolls a student (Approved), allots password |
| `POST` | `/api/super/organizations` | Create university + allot its admin credentials |
| `POST` | `/api/super/organizations/{id}/admins` | Allot (generate) an admin for a university |
| `POST` | `/api/auth/register-university` | Public university request (creates a pending org + notifies the super admin) |
| `GET` | `/api/super/requests` | Pending university requests for the super admin |
| `POST` | `/api/super/organizations/{id}/approve\|suspend\|reject` | Decide on a university (reject removes it and its admin) |
| `GET` | `/api/super/users` | Every account with role, status and university |
| `GET` | `/api/admin/competitions` | Competitions per event (team contests) |
| `DELETE` | `/api/admin/competitions/{id}` | Remove a competition and its teams |

| `GET` | `/health` | Liveness probe for hosting/monitoring (no auth) |
| `POST` | `/api/auth/change-password` | Any signed-in user changes their own password |
| `PUT` | `/api/admin/events/{id}` | Edit an event (web: Edit button on the Events table) |
| `DELETE` | `/api/admin/events/{id}` | Delete a draft/rejected event (web: Delete button) |

`User` carries `RegNo`, `Program`, `Status`, `CreatedAt`, `RejectReason`;
`Event` carries `Category` and `Fee`.
Migrations: `StudentApproval` and `EventCategoryFee` (2026-12-20).

## Screens

**Auth** — login, two-step signup (create account → university identification),
pending approval with progress indicator, rejected state.

**Student** — Home (greeting, search, featured carousel with controls,
categories, upcoming / recommended / recently-added sections), Explore (search,
category + date filter chips, grid/list view toggle), Event details (cinematic
hero with availability chips, seats, register, volunteer, competitions),
My Events (premium perforated QR passes, teams, payments), Alerts (Today /
Earlier), Profile — with a mobile bottom nav and a QR entry pass you can open
from any registration.

**University admin** — collapsible sidebar console with animated active
indicator and mobile drawer; Dashboard (icon stat cards, registrations-by-category
chart, recent activity, needs-attention, upcoming events), Access Requests
(cards, All / Pending / Rejected filters, confirmation sheet before every
decision), Events (draft → submit → approve → publish → cancel, edit/delete),
Create Event (numbered multi-section form), Competitions, Participants,
Students (enroll), Profile.

**Super admin** — the same console plus Universities (domains, invite codes,
allotted admins, suspend/approve), Uni Requests (approve/reject universities
that registered themselves), and Users (searchable list of every account).

Students get an event-discovery look, admins get a management dashboard — one
navy-and-lavender identity, different layouts per role.

## Production hardening

Out of the box, the API ships with:

- **Rate limiting** — the public auth endpoints (`login`, `signup`,
  `register-university`) allow 60 requests/min/IP and answer `429` with a
  friendly JSON error.
- **Security headers** — `X-Content-Type-Options`, `X-Frame-Options`,
  `Referrer-Policy`, `Permissions-Policy` on every response.
- **JSON errors everywhere** — unhandled exceptions on `/api/*` return
  `{"error":"…"}` (details go to the server log), unknown API routes return a
  JSON 404 instead of an empty page.
- **Fresh assets** — static files are served with `Cache-Control: no-cache`
  so users never see a stale client after an update.
- **Health probe** — `GET /health` for uptime checks.
- **Boot splash + line-icon UI** — no emoji anywhere; every icon is an inline
  SVG line icon, navbar is a sticky glass bar with scroll shadow.
- **Friendly startup diagnostics** — if the database is unreachable the app
  prints a clear fix checklist (connection string, Supabase paused?, port
  test) instead of a raw stack trace.
- **Change password** — every profile (student, admin, super) has a
  change-password card backed by `/api/auth/change-password`.

## Design tokens

| Token | Value |
| --- | --- |
| Navy | `#172554` |
| Blue | `#4568DC` |
| Lavender | `#EEF2FF` |
| Background | `#F8FAFC` |

Headings Poppins SemiBold, body Inter, 14–18px radii, soft shadows, thin
borders, plenty of whitespace.

**Motion & ambient identity** — a slow-drifting blue/violet light field with
subtle grain sits behind every page; dark surfaces (auth hero, dashboard
banner, featured cards, event heroes) flow their gradients gently. The app also
ships staggered page/card entrances, button shine + press feedback, skeleton
shimmers, modal enter/exit (Esc to close), animated nav indicators, a top
scroll-progress bar, and a branded boot splash with a loading bar. All motion
respects `prefers-reduced-motion` (static fallback), and unknown routes show a
polished 404.
