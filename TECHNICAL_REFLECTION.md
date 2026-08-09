# Technical Reflection

> Companion to `README.md`.

---

## 1. Why this implementation approach?

### Backend — ASP.NET Core 8 Web API

The requirements are a small CRUD surface with strict, centralised validation and a
fixed error contract. ASP.NET Core covers that with framework features rather than
custom code: attribute routing gives the five endpoints, model binding and
`ApiBehaviorOptions` give one interception point for malformed input, and
`IExceptionHandler` gives one place to catch everything else. A static type system
also lets the domain enforce its own rules — the compiler will not let the service
persist a status that was never parsed.

### Database — SQLite via EF Core 8

The data is a single table with no relationships and no concurrent-write pressure.
SQLite fits that exactly, needs no server to install or run, and still satisfies the
requirement that data survive a restart. It is a real relational database, so the
same EF Core code and the same migrations would move to PostgreSQL or SQL Server by
changing the provider and the connection string; nothing in the domain, service, or
controller layers is SQLite-specific.

EF Core rather than raw ADO.NET because migrations are a stated requirement and EF
generates and version-controls them, and because `DbSet<Project>` keeps the service
layer expressed in domain terms rather than in SQL strings.

### Frontend — React 18 + TypeScript, built with Vite

React was the prescribed stack. TypeScript was a deliberate addition: the backend
contract is typed, and mirroring it in `web/src/types.ts` means a renamed field or a
status value the API does not accept is a compile error rather than a runtime
surprise. The status and priority unions are derived from `as const` arrays, so the
dropdown options and the type cannot fall out of step.

Vite for the near-instant dev server and its proxy, which lets the browser talk to
one origin in development so CORS misconfiguration cannot be the reason something
does not work locally.

No state-management library, no data-fetching library, no validation library, no
form library. Each would have cost roughly as much configuration as the code it
replaced at this size — the entity mapping is ten lines, the validator is one file,
and `useProjects` is about fifty. Each would start paying for itself once the app
grows past a single screen's worth of shared state — well beyond this scope.

### Architecture — three layers, one direction

`Controller → Service → DbContext`, as specified. The controller translates HTTP and
nothing else; the service owns the business rules and never touches `HttpContext`;
EF Core is reached only from the service. Validation lives in exactly one place, so
the UI's checks are feedback rather than a second implementation of the rules.

Two choices are worth calling out:

**Services return a `Result<T>` instead of throwing.** The three outcomes the API
cares about — success, validation failure, not found — appear in the method
signature, so a caller cannot silently forget one. Using exceptions for validation
would have moved control flow into a `catch` block somewhere else and made the
signature a lie. Exceptions remain for genuine faults, where the central handler
turns them into a safe 500.

**Validation is a pure static function.** `ProjectRequestValidator.Validate` takes a
request and returns either a `ValidatedProject` or a field-error dictionary. It has
no dependencies and no state, so there is nothing to mock and tests call it
directly. Parsing into `ValidatedProject` rather than re-reading the raw request
means the service cannot persist an unvalidated value — the type system will not
hand it one.

---

## 2. What tradeoffs were made?

**Simplicity over scalability, deliberately.** `GET /projects` returns every row and
the browser filters the loaded list. That is correct for hundreds of projects and
wrong for hundreds of thousands. The alternative — paging, server-side filtering,
sort parameters — is more code and more API surface to justify before anything needs
it. The migration path is short and documented, and the moment paging exists,
filtering has to move to the server anyway.

**Abstraction skipped where it would only add indirection.** No repository layer over
EF Core: `DbContext` is already a unit of work and `DbSet<T>` already a repository,
so wrapping it would add a file per entity and buy nothing testable that real SQLite
in memory does not already provide. No AutoMapper for a ten-line mapping. No
MediatR for five endpoints. The cost of this is that swapping the ORM would touch
the service layer — an acceptable trade for a decision unlikely ever to be revisited.

**SQLite over a server database.** Bought: zero setup for a reviewer, and a test
suite that runs against the real engine in memory with no fixtures. Cost: no
concurrent writers, and no native `DateTimeOffset` type — SQLite cannot sort EF's
default text mapping, and EF's built-in binary converter rounds to the millisecond
and encodes local time, so a lossless UTC-ticks converter was needed at the storage
layer (`api/Data/Conversions/UtcTicksConverter.cs`). At agency scale — a handful of
project managers — the first cost is theoretical.

**Enums stored as text rather than integers.** Slightly larger rows, in exchange for
a database that is readable on its own and that stays correct if the enum members
are ever reordered.

**Hand-written validation over FluentValidation.** The library produces a list of
errors per field; the required contract is exactly one message per field, so its
output would have needed mapping anyway. Hand-written, the validator returns the
contract's own shape directly and reads top to bottom. The tradeoff is that a much
larger rule set would eventually be better expressed declaratively.

**Features deliberately skipped.** Authentication, paging, server-side
filtering, sorting, Docker, and deployment are all listed as optional in the
specification's priority order, and the instruction is to build them only after the
core is complete and stable. Search and a status filter were added because they are
a few lines of client-side code and make a seeded list genuinely easier to review.
Concurrency control (rowversion plus a `412`) was skipped as unjustifiable for a
single-team tool, and is the first thing that would need to change under real
multi-user load.

**Frontend tests skipped, backend tests thorough.** 61 tests cover the validation
rules, the persistence behaviour, and the HTTP contract. Nothing covers React. Given
finite time, the behaviour that a regression would actually break — the rules and the
wire contract — is on the server, and a small honest suite there is worth more than a
broad shallow one spread across both. This is a real gap, not a claim that the
frontend does not need tests.

---

## 3. What would you improve with more time?

Roughly in the order it is worth doing:

1. **Paging and server-side filtering.** `GET /projects?status=&search=&page=&size=`,
   with the client filter deleted rather than left as a second implementation.
   Necessary before the list grows, and the two must not coexist.
2. **Optimistic concurrency.** A rowversion column, `If-Match`, and a `412`, so two
   project managers editing the same row do not silently overwrite each other.
3. **Authentication and per-user scoping.** Currently every caller sees everything.
4. **Accessibility.** A real focus trap in the modal (currently it labels itself,
   closes on Escape, and moves focus inside on open — but focus can still leave it),
   an `aria-live` region announcing save and delete results, and a full keyboard and
   screen-reader pass over the table.
5. **Clients as a first-class entity.** Client name is free text, so "Northwind" and
   "Northwind Trading" are different clients. A `Clients` table with a foreign key
   would fix the data-quality problem and make per-client views possible.
6. **Structured logging and health checks** beyond the current `/health` endpoint —
   request correlation IDs, and something that fails when the database is unreachable.

---

## 4. What was the most challenging part?

The most challenging part was initially writing the `requirements.md` and making sure
the requirements were clear and complete. Once the requirements were properly defined,
the development process became much more straightforward and continuous.

Another challenge was reviewing and double-checking the work produced during
development. Although the automated tests completed successfully without errors, I
still found it important to manually review the implementation and verify that the
functionality, behavior, and overall code quality matched the requirements. This
additional review helped ensure that passing automated tests did not overlook
potential issues or areas for improvement.

---

## 5. Were AI tools used?

Yes. I used Claude Code throughout most of the development process. I first created a
detailed `requirements.md` containing the project requirements and expected behavior.
After that, Claude Code assisted with the development from start to finish.

I reviewed the generated code against the requirements, ran the automated tests, and
manually checked the application to make sure everything worked as expected. When I
found areas that needed improvement, I asked Claude Code to make the necessary changes
and then re-tested the implementation.
