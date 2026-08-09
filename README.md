# Client Project Tracker

## 1. Project overview

A project-tracking tool for a digital agency. Project managers can view, create,
edit, and delete client projects, and track each project's status, priority, and
dates.

A project records the client it belongs to, its name and description, where it is in
its lifecycle (`Planning` → `In Progress` → `On Hold` → `Completed`), its priority
(`Low`, `Medium`, `High`), and optional start and due dates. The list shows every
project newest-first, flags anything overdue, and can be searched and filtered by
status.

Scope is deliberately narrow — a complete, well-structured CRUD app rather than a
larger one with unfinished features. §10 records the decisions made where the
specification left room, and `TECHNICAL_REFLECTION.md` covers the reasoning behind
the approach.

---

## 2. Technology stack

| Layer    | Choice                                        |
| -------- | --------------------------------------------- |
| Backend  | ASP.NET Core 8 Web API (C#)                   |
| Data     | SQLite via Entity Framework Core 8            |
| Frontend | React 18 + TypeScript, built with Vite 5      |
| Tests    | xUnit, `WebApplicationFactory`, SQLite in-memory |
| API docs | Swashbuckle (Swagger UI, development only)    |

No other runtime dependencies. Rationale is in `TECHNICAL_REFLECTION.md` §1.

---

## 3. Prerequisites

- **.NET 8 SDK** — or a newer SDK with the .NET 8 targeting pack. Check with
  `dotnet --list-sdks`.
- **Node.js 18+** and npm. Check with `node --version`.

Nothing else to install: SQLite needs no server, and the EF Core CLI is restored as a
project-local tool in step 1 below.

---

## 4. Installation

```bash
git clone <repository-url>
cd fullstackdev

dotnet tool restore            # restores the pinned dotnet-ef local tool
dotnet restore                 # backend packages
npm install --prefix web       # frontend packages
```

---

## 5. Configuration

The API reads its connection string from configuration under the key
`ConnectionStrings:Default`. **No credential-bearing value is committed.**

| Setting                    | Where it comes from                       | Example                          |
| -------------------------- | ----------------------------------------- | -------------------------------- |
| `ConnectionStrings__Default` | Environment variable or user-secrets    | `Data Source=projecttracker.db`  |
| `Cors__AllowedOrigins__0`  | Environment variable                       | `http://localhost:5173`          |
| `API_PROXY_TARGET`         | `web/.env` (optional)                      | `http://localhost:5080`          |
| `VITE_API_BASE_URL`        | `web/.env` (optional)                      | `https://api.example.com`        |

For local development, `api/appsettings.Development.json` already supplies a SQLite
file path and the `http://localhost:5173` CORS origin. A relative file path is not a
secret, so it is safe to commit; anything sensitive belongs in an environment
variable or user-secrets:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "<value>" -p api
```

The API refuses to start with a clear message if the connection string is missing, so
a misconfigured environment fails immediately rather than at the first request.

Frontend settings are optional — see `web/.env.example`. `.env` is git-ignored.

---

## 6. Database setup

No manual step is needed for local development: on startup in the Development
environment the API applies any pending migrations and, if the database is empty,
seeds four example projects so the UI has something to show.

To manage the schema explicitly:

```bash
dotnet ef database update -p api            # apply migrations
dotnet ef migrations add <Name> -p api      # create a migration after a model change
```

Delete `api/projecttracker.db` to start from a clean database.

> Automatic migration on startup is a **development convenience only**. Other
> environments should apply migrations as a deliberate deployment step rather than as
> a side effect of a process starting.

---

## 7. Running the application

Two terminals:

```bash
# Backend — http://localhost:5000 (Swagger UI at /swagger)
dotnet run --project api

# Frontend — http://localhost:5173
npm run dev --prefix web
```

Then open <http://localhost:5173>.

The dev server proxies API routes to the backend, so the browser stays on a single
origin and local development never depends on CORS being configured correctly.

> **If port 5000 is already in use**, run the API elsewhere and point the proxy at it:
>
> ```bash
> ASPNETCORE_URLS=http://localhost:5080 dotnet run --project api --no-launch-profile
> API_PROXY_TARGET=http://localhost:5080 npm run dev --prefix web
> ```

---

## 8. API endpoints

| Method   | Route           | Success            | Failure                    |
| -------- | --------------- | ------------------ | -------------------------- |
| `GET`    | `/projects`     | `200`              | `500`                      |
| `GET`    | `/projects/:id` | `200`              | `404`                      |
| `POST`   | `/projects`     | `201` + `Location` | `400`                      |
| `PUT`    | `/projects/:id` | `200`              | `400`, `404`               |
| `DELETE` | `/projects/:id` | `204`              | `404`                      |

`PUT` is a full replacement and applies exactly the same validation rules as `POST`;
optional fields omitted from the body are cleared, not preserved.

### `POST /projects`

Request:

```json
{
  "clientName": "Northwind Trading",
  "projectName": "Website redesign",
  "description": "Rebuild the public marketing site.",
  "status": "In Progress",
  "priority": "High",
  "startDate": "2026-08-10",
  "dueDate": "2026-08-24"
}
```

Response — `201 Created`, `Location: http://localhost:5000/projects/1`:

```json
{
  "id": 1,
  "clientName": "Northwind Trading",
  "projectName": "Website redesign",
  "description": "Rebuild the public marketing site.",
  "status": "In Progress",
  "priority": "High",
  "startDate": "2026-08-10",
  "dueDate": "2026-08-24",
  "createdAt": "2026-08-09T04:17:45.6456876+00:00",
  "updatedAt": "2026-08-09T04:17:45.6456876+00:00"
}
```

### `GET /projects`

`200 OK` — an array of the object above, newest first.

### `PUT /projects/1`

Same request body as `POST`; responds `200 OK` with the updated project.

### `DELETE /projects/1`

`204 No Content`, with an empty body.

### Error responses

Every validation failure — whatever caused it — returns `400` with this shape:

```json
{
  "message": "Validation failed",
  "errors": {
    "clientName": "Client name is required.",
    "dueDate": "Due date must be on or after the start date."
  }
}
```

A missing record returns `404`:

```json
{ "message": "Project 42 was not found." }
```

An unexpected fault returns `500` with a safe, generic message. Stack traces,
connection strings, and internal type names are never sent to the client:

```json
{ "message": "An unexpected error occurred." }
```

---

## 9. Validation

Server-side validation is authoritative. The React form's own checks are a UX
convenience and never the only gate.

| Field         | Rule                                                              |
| ------------- | ----------------------------------------------------------------- |
| `clientName`  | Required. Empty and whitespace-only are invalid. Max 200 chars.   |
| `projectName` | Required. Empty and whitespace-only are invalid. Max 200 chars.   |
| `description` | Optional. Max 2000 chars.                                          |
| `status`      | Must be `Planning`, `In Progress`, `On Hold`, or `Completed`.      |
| `priority`    | Must be `Low`, `Medium`, or `High`.                                |
| `startDate`   | Optional. `yyyy-MM-dd`.                                            |
| `dueDate`     | Optional. When both dates are given, must be on or after `startDate`. |

**All** failures for a request are returned together, not just the first — so a form
can highlight every offending field at once. Accepted names are stored trimmed, and a
whitespace-only description is stored as `null`.

Status and priority parsing is case-insensitive, and an unknown value's message lists
the permitted ones. The length caps live in `api/Domain/ProjectRules.cs` and are read
by both the validator and the EF Core model, so the two cannot drift apart.

---

## 10. Assumptions

Decisions made where the specification left room:

1. **Routes have no `/api` prefix.** §3 lists them as `/projects`, so that is what
   they are, rather than the more common `/api/projects`.
2. **`status` and `priority` are required on create.** §2 marks their "Required"
   column `—` rather than yes or no. Defaulting them (`Planning`/`Medium`) would have
   been friendlier, but then `POST` and `PUT` would disagree about what a missing
   field means, and §3 requires `PUT` to use the same rules as `POST`. An explicit
   contract that behaves identically on both verbs is easier to reason about.
3. **`PUT` is a full replacement, not a merge.** REST convention, and the only
   reading under which "the same validation rules as `POST`" is meaningful.
4. **A 404 wins over a 400 on `PUT`.** Existence is checked before the body is
   validated: a request against a project that does not exist is a 404 regardless of
   what it contains.
5. **Field limits of 200/2000 characters** are not in the spec. Unbounded text
   columns are a real problem, so limits are enforced and documented.
6. **Timestamps** (`createdAt`, `updatedAt`) are not in the domain model. They cost
   almost nothing, make "newest first" meaningful, and are useful in support.
7. **Search and status filtering run in the browser** over the already-loaded list.
   These are optional features from §12; at this size, client-side is honest and
   keeps the API surface small. Once the list needs paging, filtering belongs in the
   API as query parameters.
8. **Client and project names are free text.** A real system would promote clients to
   their own table so "Northwind" and "Northwind Trading" cannot drift apart. Out of
   scope here.

---

## 11. Testing

```bash
dotnet test                      # 61 tests — the single documented command
npm run typecheck --prefix web   # frontend type checking
```

The suite is split by what each layer can actually prove:

- **Validator** (unit) — every rule in §9, including whitespace-only names, boundary
  lengths, each permitted enum label, case-insensitive parsing, equal start/due
  dates, and that a bad request reports *all* its problems in one pass.
- **Service** (real SQLite, in memory) — persistence, that data survives being read
  back through a fresh context, ordering, that an invalid create writes nothing and
  an invalid update leaves the stored row untouched, and that `UpdatedAt` moves while
  `CreatedAt` does not.
- **HTTP** (`WebApplicationFactory`) — the contract itself: `201` with a `Location`
  header that resolves, `200`, `204`, `404`, and that every `400` carries the exact
  envelope, including for malformed JSON and unparsable dates. None of that code runs
  in a service unit test.

Every case in the specification's §11 checklist is covered.

Tests run against real SQLite rather than the EF in-memory provider, which does not
enforce constraints or translate queries the way the real database does — tests
written against it can pass while the application fails. The schema is built by
running the migrations, which checks them as a side effect. Timestamps come from an
injected `TimeProvider`, so they are asserted exactly rather than approximately.

---

## Architecture

```
React  ──HTTP──▶  ProjectsController  ──▶  IProjectService  ──▶  AppDbContext  ──▶  SQLite
                  (status codes only)      (rules, mapping)      (persistence)
```

```
api/
  Controllers/    HTTP only — routing and status codes
  Services/       use cases; Validation/ holds the authoritative rules
  Data/           DbContext, entity configuration, value conversions, seeding
  Domain/         entities, enums, shared field limits
  Contracts/      request/response records and entity→wire mapping
  Common/         Result, enum labels, error-shape helpers
  Tests/          xUnit — Unit/ and Integration/
web/src/
  api/            fetch client and the typed endpoint surface
  components/     presentational, form, and dialog components
  hooks/          useProjects — the one piece of shared state
  lib/            date helpers
```

Three layers, one direction, no shortcuts around them. The controller holds no
business rules and never touches EF Core; the service never touches `HttpContext`.
Validation lives in the service layer only — the UI's checks are for feedback, not
enforcement, and neither the controller nor the React form re-implements a rule.

**Services return a `Result<T>` rather than throwing.** The three outcomes the API
cares about — success, validation failure, not found — are visible in the method
signature, so a caller cannot forget one. Exceptions are reserved for genuine faults.

**Errors are handled centrally**, not with a `try`/`catch` in each endpoint:

- `UnhandledExceptionHandler` (an `IExceptionHandler`) logs any unhandled exception
  server-side and returns a safe generic 500.
- `InvalidModelStateResponseFactory` routes model-binding failures — a malformed body
  or an unparsable date — through the same envelope as business validation. Without
  it those would return ASP.NET's default `ProblemDetails`, a different shape from
  every other 400 the API emits. Framework messages are discarded rather than
  forwarded, because they leak internal type names such as
  ``System.Nullable`1[System.DateOnly]`` to the client.

---

## Frontend behaviour

The API is the authority on validity, so the form does not try to pre-empt it. It
submits, then renders each returned error against the field it belongs to rather than
as one generic banner — `ApiError` carries the `errors` dictionary straight through.
Typing `"   "` into Client Name demonstrates the whole path.

- **Loading states** on every async operation — the list, the form's Save button, and
  the delete confirmation each show progress and disable their controls.
- **Empty state** — "No projects found. Create your first project to get started."
- **Error state** — if the API is unreachable the app stays usable and explains
  itself, with a Try again button. It never renders a blank page or fails silently.
- **Delete** requires confirmation. If the project was already deleted in another tab,
  the 404 is treated as success and the list is resynced from the server, since the
  rest of it may be stale too.
- **Status and priority** are shown as labelled badges — colour is reinforcement, never
  the only signal.
- The table scrolls horizontally on narrow screens; the layout reflows above it.

---

## Known limitations

- **No authentication or authorisation.** Every caller sees every project. Listed as
  optional in §12 and not reached.
- **No paging.** `GET /projects` returns everything; fine for hundreds, not for
  hundreds of thousands.
- **No concurrency control.** Two people editing the same project — last write wins. A
  rowversion column and a `412` would fix it.
- **No frontend tests.** The API carries the behaviour worth protecting, and a small
  honest suite beats a broad shallow one. Vitest plus Testing Library over the form's
  error rendering is the first thing to add.
- **The modal does not trap focus.** It labels itself, closes on Escape, and moves
  focus inside on open, but a full trap needs a library to do properly — better to
  state the limit than imply it is handled.
