# Task Manager

A small web application for keeping track of personal tasks.

> As a user, I want to securely manage my tasks, including their status and due date, so I can organise my work and track what needs to be completed.

## Run locally

Install the .NET 10 SDK, Node.js 24.15 or later in the 24.x line with npm, and PostgreSQL with its command-line tools. Python 3 is used for the optional HTTP checks. The application was developed against PostgreSQL 18.

Create a development database on a local PostgreSQL server. Set `PGHOST`, `PGPORT`, `PGUSER` and your local PostgreSQL authentication as needed.

```sh
createdb bla_tasks
psql -d bla_tasks -v ON_ERROR_STOP=1 -f database/001_initial.sql
```

The SQL script creates separate account and task tables, their constraints and an index for owner-scoped queries. It runs in a transaction and can be applied again to the same initial schema. Apply scripts in filename order as the schema evolves.

Set `ConnectionStrings__Tasks` for the API. Change the example username and supply any password required by your local database through your environment.

```sh
export ConnectionStrings__Tasks='Host=localhost;Port=5432;Database=bla_tasks;Username=postgres'
export ASPNETCORE_ENVIRONMENT=Development

dotnet run --project backend/src/TaskManager.Api -- --seed-demo
dotnet run --project backend/src/TaskManager.Api
```

The API runs on `http://127.0.0.1:5188`. The optional seed command creates two fictional accounts with one task each. Both demo accounts use `LocalDemo2026!`. Use the seed command against a development database.

| Email | Sample task |
| --- | --- |
| `alex@example.test` | Prepare the weekly review |
| `sam@example.test` | Review the budget |

In a second terminal:

```sh
cd frontend
npm ci
npm start
```

Open [the local application](http://localhost:4200). Angular proxies requests under `/api` to the API, so the browser uses a single origin.

## Design

| Layer | Responsibility |
| --- | --- |
| Domain | Task fields, validation and status rules. |
| Application | Task and account use cases, plus interfaces for persistence and password hashing. |
| Infrastructure | Npgsql queries, row mapping and ASP.NET Core Identity password hashing. |
| API | Authentication, request validation, HTTP status codes and dependency injection. |
| Angular 22 | Standalone pages, reactive forms, a route guard and the built-in HTTP XSRF interceptor. |

One ASP.NET Core host exposes separate account and task controllers. This is the project's interpretation of “a second API” and the exercise's MVC wording. Angular provides the user interface.

The account controller issues an HTTP-only session cookie after a successful login. Unsafe requests require an ASP.NET Core antiforgery token. Angular reads the separate `XSRF-TOKEN` cookie and sends it as a header on relative API requests. The session lasts up to eight hours and logout clears the browser cookie. In production, serve the SPA and API on the same HTTPS origin and persist the ASP.NET Core data protection keys. The local HTTP profile is for development.

The API takes the owner ID from the authenticated identity. Every task read, change and deletion includes the owner ID in the SQL predicate. The database enforces unique normalised emails and rejects invalid task statuses. SQL parameters keep values separate from the statement.

## API and rules

| Method and path | Result |
| --- | --- |
| `GET /api/auth/csrf` | 204 and a request token cookie. Obtain a new token after changing identity. |
| `POST /api/auth/register` | 201, or 409 for an email already registered. |
| `POST /api/auth/login` | 204 and a session cookie, or 401 for invalid credentials. |
| `GET /api/auth/me` | 200 with the current account identity. |
| `POST /api/auth/logout` | 204 and clears the session cookie. |
| `GET /api/tasks` | 200 with the owner's tasks ordered by due date and ID. |
| `GET /api/tasks/{id}` | 200 with a task, or 404. |
| `POST /api/tasks` | 201 with the task and its location. |
| `PUT /api/tasks/{id}` | 204, or 404. |
| `DELETE /api/tasks/{id}` | 204, or 404. |

Task routes, `me` and logout require a session. Invalid task fields return 400 with field errors. A task owned by another account returns the same 404 as a missing task. Titles and descriptions are required after trimming and limited to 120 and 2,000 characters. Due dates use `YYYY-MM-DD` and represent calendar dates. Past dates are allowed. New tasks start as `Pending`. Updates may choose `Pending`, `InProgress` or `Completed`, including reopening a completed task. Registration requires an email of up to 254 characters and a password of 12 to 128 characters.

## Verify

```sh
dotnet build backend/TaskManager.slnx
dotnet test backend/TaskManager.slnx
```

Set `TEST_POSTGRES` to the connection string of a **disposable migrated database** to include the PostgreSQL integration test. Start the API with a disposable database before running the HTTP checks. The HTTP checks register two new test accounts per run.

```sh
TEST_POSTGRES="$ConnectionStrings__Tasks" dotnet test backend/TaskManager.slnx
python3 tests/http_smoke.py
```

```sh
cd frontend
npm ci
npm run build
npm test -- --watch=false
```

## Live review

1. Sign in as Alex. Create a task with a past due date, reload, and mark it completed.
2. Sign out and sign in as Sam. Show that only Sam's tasks are visible.
3. Return to Alex. Cancel a deletion first, then confirm it and show the updated list.
4. Open the task controller, the SQL adapter, and the HTTP checks. Trace the owner claim to the query parameters.
5. Use [GENAI.md](GENAI.md) to show the generated code, verification and changes made during review.

This exercise uses local account registration. Account recovery, email verification, login throttling and server-side session revocation are outside its scope. For public deployment, those controls and HTTPS hosting would need a deployment design.
