# Client Project Tracker — Requirements

> Full specification. Not loaded into every session — pull it in with
> `@docs/requirements.md` when working on scope, or read it directly.
> Durable per-session rules (stack, commands, enums, error contract) live in `CLAUDE.md`.

---

## 1. Purpose & Scope

A project-tracking tool for a digital agency. Project managers can view, create, edit,
and delete client projects, and track each project's status, priority, and dates.

The goal is **quality, maintainability, correctness, and clear documentation** — not
feature count. A complete, well-structured CRUD app with solid validation, error
handling, and docs beats a larger app with unfinished features.

When choosing between approaches, prefer the simplest one that is correct,
maintainable, testable, easy to understand, and appropriate to this scope.

---

## 2. Domain Model

| Field         | Type   | Required | Notes                                      |
| ------------- | ------ | -------- | ------------------------------------------ |
| `id`          | —      | assigned | Server-generated                           |
| `clientName`  | string | yes      | Non-empty after trimming                   |
| `projectName` | string | yes      | Non-empty after trimming                   |
| `description` | string | no       | Free text                                  |
| `status`      | enum   | —        | See below                                  |
| `priority`    | enum   | —        | See below                                  |
| `startDate`   | date   | no       |                                            |
| `dueDate`     | date   | no       | Must not precede `startDate` when both set |

**Status** — `Planning`, `In Progress`, `On Hold`, `Completed`

**Priority** — `Low`, `Medium`, `High`

Do not add values to either enum. Represent both as constants/enums in code rather
than scattered string literals.

---

## 3. Backend API

| Method   | Route           | Success | Failure modes         |
| -------- | --------------- | ------- | --------------------- |
| `GET`    | `/projects`     | 200     | 500                   |
| `GET`    | `/projects/:id` | 200     | 404                   |
| `POST`   | `/projects`     | 201     | 400 (validation)      |
| `PUT`    | `/projects/:id` | 200     | 400 (validation), 404 |
| `DELETE` | `/projects/:id` | 204     | 404                   |

Conventional REST throughout. Consistent JSON responses. Framework-idiomatic status
codes are acceptable where they differ slightly from the table.

`PUT` uses the same validation rules as `POST`.

---

## 4. Validation Rules

Server-side validation is authoritative. Client-side validation is a UX convenience
only and must never be the sole gate.

1. `clientName` is required. Empty strings and whitespace-only values are invalid.
2. `projectName` is required. Empty strings and whitespace-only values are invalid.
3. `status` must be one of the four permitted values.
4. `priority` must be one of the three permitted values.
5. When both dates are supplied, `dueDate >= startDate`.

Return **all** validation failures for a request, not just the first one.

---

## 5. Error Contract

Validation failures return `400` with a per-field error map:

```json
{
  "message": "Validation failed",
  "errors": {
    "projectName": "Project name is required",
    "priority": "Priority must be Low, Medium, or High"
  }
}
```

Never return a bare `{"error": "Bad Request"}` — messages must tell the caller what
to fix.

Handle errors centrally (middleware, exception filter, or the framework's equivalent)
rather than repeating try/catch blocks per endpoint.

Responses must never expose stack traces, connection strings, passwords, API keys, or
internal implementation details. Log unexpected errors server-side; return a safe,
generic message to the client.

---

## 6. Frontend

### 6.1 Project list

The main page. Columns, at minimum:

Client Name · Project Name · Status · Priority · Start Date · Due Date · Actions

Actions: **Edit** and **Delete**.

Status and priority must be distinguishable **without relying on color alone** — use
a label, icon, or shape alongside any color coding.

### 6.2 Create

Form fields: Client Name, Project Name, Description, Status, Priority, Start Date,
Due Date.

Client-side validation where it helps. Surface server validation errors against the
specific fields they belong to, not as one generic banner.

### 6.3 Edit

Loads the project's current values into the form. Same validation rules as create.

### 6.4 Delete

Requires a confirmation step. On success, refresh the list. Handle failure (including
a 404 from a project deleted in another tab) gracefully.

---

## 7. UX Requirements

- Clear layout and navigation
- Responsive
- Actionable validation messages
- **Loading states** on every async operation
- **Empty state**, e.g.
  ```
  No projects found.
  Create your first project to get started.
  ```
- **Error states** — if the API is unreachable, the app stays usable and shows an
  explanatory message. It must not fail silently or render a blank page.
- Confirmation before any destructive action

---

## 8. Architecture

```
Frontend
    ↓
REST API
    ↓
Service / Business Logic
    ↓
Database
```

Separation of concerns between layers; business rules (validation, enum constraints)
belong in the service layer, not duplicated in controllers and UI.

No microservices, event buses, CQRS, or similar patterns — they buy nothing at this
size.

---

## 9. Database

A relational or document database appropriate to the chosen stack. Data must
**persist** — in-memory storage only is not acceptable for the main store.

Include:

- Database configuration
- Schema / model definitions
- Migrations or an initialization script
- Seed data, if it makes the app easier to evaluate

Credentials come from environment variables or local-development config files. Never
committed.

---

## 10. Security

- No secrets in Git: no DB passwords, API keys, tokens, or credential-bearing
  connection strings.
- Validate all input server-side.
- Do not leak internals in error responses (see §5).

---

## 11. Testing

Cover the business logic and API behavior. Minimum cases:

- [ ] Get all projects
- [ ] Get existing project
- [ ] Get nonexistent project → 404
- [ ] Create valid project → 201
- [ ] Reject missing `clientName`
- [ ] Reject missing `projectName`
- [ ] Reject invalid `status`
- [ ] Reject invalid `priority`
- [ ] Reject `dueDate` earlier than `startDate`
- [ ] Update existing project
- [ ] Update nonexistent project → 404
- [ ] Delete existing project → 204
- [ ] Delete nonexistent project → 404

Tests must be runnable with a single documented command.

---

## 12. Priority Order

Optional: search, status filter, priority filter, sorting, authentication, Docker,
deployment.

Build these **only after** the core is complete and stable. If time runs short, work
down this list in order:

1. CRUD functionality
2. Validation
3. Error handling
4. Clean architecture
5. UI usability
6. Documentation
7. Testing
8. Optional features

---

## 13. Code Style

Follow the conventions of the chosen language and framework. Beyond that:

- Constants/enums instead of magic strings for status and priority
- No duplicated business logic between layers
- No dead code or unused dependencies
- Comments explain **why**, not what

---

## 14. Git

Meaningful `.gitignore` covering at least:

```
node_modules/
bin/
obj/
.env
.env.local
.vscode/
.idea/
build artifacts
```

Conventional commit messages:

```
feat: add project CRUD API
feat: add project management UI
feat: add project validation
fix: prevent invalid project date ranges
docs: add setup instructions
test: add project API tests
```

---

## 15. README

`README.md` must contain, in this order:

1. **Project overview** — what the app does
2. **Technology stack**
3. **Prerequisites** — what to install first
4. **Installation** — step by step
5. **Configuration** — required environment variables (placeholders only, never real
   values)
6. **Database setup** — how to initialize or migrate
7. **Running the application** — commands for backend and frontend
8. **API endpoints** — the five routes with example request/response bodies
9. **Validation** — the rules from §4
10. **Assumptions** — decisions made where the spec was ambiguous
11. **Testing** — how to run the suite

---

## 16. Technical Reflection

A separate document answering:

1. **Why this implementation approach?** Practical reasoning for the frontend
   framework, backend framework, database, and architecture.
2. **What tradeoffs were made?** Simplicity vs. scalability, speed vs. abstraction,
   database choice, validation strategy, features deliberately skipped.
3. **What would you improve with more time?** Realistic items — more tests,
   accessibility, auth, filtering/search, deployment, performance.
4. **What was the most challenging part?** The actual technical challenge and how it
   was resolved. Do not invent one.
5. **Were AI tools used?** Answer honestly. If yes, name the tools, state what they
   were used for, and describe how the output was reviewed, modified, and validated.

> **Write items 4 and 5 yourself.** An assistant has no memory of what actually went
> wrong during development, so anything it produces for #4 is fabrication — exactly
> what the question forbids. And an AI-authored answer to #5 will not survive a
> follow-up question in an interview.

---

## 17. Definition of Done

- [ ] All five endpoints work end to end
- [ ] Every validation rule in §4 enforced server-side and covered by a test
- [ ] Error responses match the §5 contract; no internals leaked
- [ ] Frontend handles loading, empty, and error states
- [ ] Data survives an application restart
- [ ] Test suite passes
- [ ] Application builds cleanly
- [ ] No unused code or dependencies
- [ ] README complete and accurate
- [ ] Technical reflection written
- [ ] No secrets in Git history
