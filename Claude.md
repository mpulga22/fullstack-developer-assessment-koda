# CLAUDE.md

## Stack

ASP.NET Core 8 Web API + React (Vite) + SQLite via EF Core

## Layout

api/ Controllers → Services → EF DbContext
web/src/ React app; API client in src/api/
api/Tests/ xUnit

## Commands

dotnet run --project api # :5000
dotnet ef migrations add <Name> -p api
dotnet test
npm run dev --prefix web # :5173

## Domain constraints

Status: Planning | In Progress | On Hold | Completed
Priority: Low | Medium | High
Never add values to these enums.
dueDate >= startDate when both present.
clientName and projectName required; whitespace-only is invalid.

## API conventions

Validation failures → 400 with:
{ "message": "Validation failed", "errors": { "<field>": "<message>" } }
Never a bare {"error": "Bad Request"}.
201 on create, 204 on delete, 404 on missing id.

## Rules

Server-side validation is authoritative — client-side is UX only.
Connection strings from env/user-secrets. Never commit .env.
No microservices, CQRS, event buses.

Full requirements: @docs/requirements.md
