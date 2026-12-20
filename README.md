# Task Manager

A private workspace to organise tasks by status and due date.

[Run locally](#run-locally) · [Try the demo](#try-the-demo) · [System design](#system-design-and-trade-offs) · [Run the tests](#run-the-tests)

![Dashboard showing task totals, the task list and the add-task form](docs/screenshots/dashboard.png)

<details>
<summary>See the sign-in and mobile screens</summary>

<table>
  <tr><th>Sign in</th><th>Mobile</th></tr>
  <tr>
    <td><img src="docs/screenshots/sign-in.png" width="620" alt="Sign-in form with email and password fields" /></td>
    <td><img src="docs/screenshots/mobile.png" width="210" alt="Mobile dashboard with status totals and an Add task button" /></td>
  </tr>
</table>

</details>

> **User story.** As a user, I want to securely manage my tasks, including their status and due date, so I can organise my work and track what needs to be completed.

## Run locally

Install the **.NET 10 SDK**, **Node.js 24.15+ in the 24.x line** with npm, and **PostgreSQL** with its command-line tools. Start PostgreSQL, then run these commands from the repository root. Adjust your local connection settings as needed.

```sh
createdb bla_tasks
psql -d bla_tasks -v ON_ERROR_STOP=1 -f database/001_initial.sql

export ConnectionStrings__Tasks='Host=localhost;Port=5432;Database=bla_tasks;Username=postgres'
export ASPNETCORE_ENVIRONMENT=Development

dotnet run --project backend/src/TaskManager.Api -- --seed-demo
dotnet run --project backend/src/TaskManager.Api
```

In a second terminal, install and start Angular.

```sh
cd frontend
npm ci
npm start
```

Open [the local app](http://localhost:4200). Angular proxies `/api` to ASP.NET Core on port `5188`.

## Try the demo

Sign in as `alex@example.test` or `sam@example.test` with the demo password `LocalDemo2026!`.

1. As Alex, add a task with a past due date, reload, and mark it completed.
2. Sign in as Sam and check that only Sam's tasks are visible.
3. Return to Alex, cancel a deletion, then confirm it.

## System design and trade-offs

```mermaid
flowchart TD
    UI["Angular · Pages and forms"] --> API["ASP.NET Core · Account and task controllers"]
    API --> APP["Application · Use cases and interfaces"]
    APP --> DOMAIN["Domain · Task rules"]
    APP -->|"calls through an interface"| STORE["Infrastructure · Npgsql and password hashing"]
    STORE --> DB[("PostgreSQL · Accounts and tasks")]
```

- **One host with two controllers.** Accounts and tasks share one setup and one deployment. This is the project's reading of “second API”. ASP.NET Core MVC serves the API, and Angular renders the pages.
- **Clean Architecture with direct SQL.** Domain rules can be tested without ASP.NET Core or PostgreSQL. Infrastructure implements Application's storage interfaces. Direct Npgsql queries make ownership checks easy to see and require us to maintain the SQL ourselves.
- **Same-origin sessions.** ASP.NET Core uses an HTTP-only cookie and checks the CSRF header on writes. Angular uses its built-in XSRF interceptor. A public deployment would need HTTPS on a shared origin and persistent data protection keys.

### Follow a task update

```mermaid
sequenceDiagram
    participant UI as Angular
    participant API as Task API
    participant App as Task service
    participant DB as PostgreSQL

    UI->>API: PUT task with session cookie and CSRF header
    API->>App: Pass task ID and signed-in account ID
    App->>App: Validate the input
    App->>DB: Update by task ID and owner ID
    DB-->>App: Number of rows updated
    App-->>API: Task updated or missing
    API-->>UI: 204 if updated or 404 if no match
```

Start with [the controller](backend/src/TaskManager.Api/TasksController.cs) and follow the account ID into [the SQL store](backend/src/TaskManager.Infrastructure/PostgresTaskStore.cs). A missing task and another account's task both return `404`.

The [account API](backend/src/TaskManager.Api/AuthController.cs) covers registration, sign-in and sign-out. New tasks start as **Pending** and can move to **In progress** or **Completed**. A due date is a calendar day, and past dates are allowed. Angular uses standalone pages, reactive forms and local signals.

## Run the tests

Run the .NET checks from the repository root and the Angular checks from `frontend`.

```sh
dotnet build backend/TaskManager.slnx
dotnet test backend/TaskManager.slnx

cd frontend
npm ci
npm run build
npm test -- --watch=false
```

For integration and HTTP checks, apply the schema to a **disposable database** and start the API against it. Run these commands from the root with Python 3 available.

```sh
TEST_POSTGRES="$ConnectionStrings__Tasks" dotnet test backend/TaskManager.slnx
python3 tests/http_smoke.py
```

See [GENAI.md](GENAI.md) for the prompts, code samples, TDD cycles and later regression checks.
