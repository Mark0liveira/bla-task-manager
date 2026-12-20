# Task Manager

A private workspace for your tasks. Add a due date, update the status as work moves forward, and see what is still open at a glance.

[Run locally](#run-locally) · [Try the demo](#try-the-demo) · [Explore the architecture](#how-it-works) · [Run the tests](#run-the-tests)

![Desktop dashboard with status totals, a task list and a form for adding a task](docs/screenshots/dashboard.png)

<table>
  <thead>
    <tr><th>Sign in</th><th>Tasks on mobile</th></tr>
  </thead>
  <tbody>
    <tr>
      <td><img src="docs/screenshots/sign-in.png" width="620" alt="Sign-in screen with email and password fields" /></td>
      <td><img src="docs/screenshots/mobile.png" width="210" alt="Mobile dashboard with status totals and an Add task button" /></td>
    </tr>
  </tbody>
</table>

These screenshots show the running Angular app with sample data.

## User story

> As a user, I want to securely manage my tasks, including their status and due date, so I can organise my work and track what needs to be completed.

## Run locally

You need the **.NET 10 SDK**, **Node.js 24.15+ in the 24.x line** with npm, and **PostgreSQL** with its command-line tools. This project was tested with PostgreSQL 18. Python 3 is only needed for the optional HTTP checks.

### 1. Set up the database

Start a local PostgreSQL server. Set `PGHOST`, `PGPORT` and `PGUSER` if your local defaults are different. From the repository root, run these commands.

```sh
createdb bla_tasks
psql -d bla_tasks -v ON_ERROR_STOP=1 -f database/001_initial.sql
```

The SQL script creates separate tables for accounts and tasks, plus an index for finding tasks by owner and due date. It runs in a transaction and can be run again on the same initial schema.

### 2. Set up the API

Use a connection string for the database you just created. Change the username, port or password to match your local setup.

```sh
export ConnectionStrings__Tasks='Host=localhost;Port=5432;Database=bla_tasks;Username=postgres'
export ASPNETCORE_ENVIRONMENT=Development

dotnet run --project backend/src/TaskManager.Api -- --seed-demo
dotnet run --project backend/src/TaskManager.Api
```

The API listens on `http://127.0.0.1:5188`. The optional seed command creates the two demo accounts in a development database.

### 3. Start Angular

In a second terminal, from the repository root, run these commands.

```sh
cd frontend
npm ci
npm start
```

Open [the local app](http://localhost:4200). The Angular development server forwards `/api` requests to ASP.NET Core, so the browser uses the same origin for the UI and the API.

## Try the demo

Both local demo accounts use the password `LocalDemo2026!`.

| Account | Sample task |
| --- | --- |
| `alex@example.test` | Prepare the weekly review |
| `sam@example.test` | Review the budget |

1. Sign in as Alex and add a task with a past due date. Reload the page and mark the task as completed.
2. Sign out and sign in as Sam. Check that Alex's task is missing from Sam's list.
3. Sign back in as Alex. Cancel the deletion once, then confirm it and check that the list updates.

## How it works

### The parts of the app

Follow the solid arrows to see how a request travels. The dashed arrow shows that Infrastructure implements the interfaces defined by Application.

```mermaid
flowchart LR
    UI["Angular<br/>Pages, forms and task list"] -->|"HTTP requests"| API["ASP.NET Core<br/>Account and task controllers"]
    API --> APP["Application<br/>Account and task use cases"]
    APP --> DOMAIN["Domain<br/>Task rules and validation"]
    APP -->|"calls through an interface"| DATA["Infrastructure<br/>Npgsql and password hashing"]
    DATA -.->|"implements interfaces from"| APP
    DATA -->|"parameterised SQL"| DB[("PostgreSQL<br/>Accounts and tasks")]

    classDef frontend fill:#f0ebff,stroke:#5336bf,color:#252044
    classDef backend fill:#e8ecfb,stroke:#53639d,color:#1d2542
    classDef storage fill:#e5f5e9,stroke:#53836a,color:#24533a
    class UI frontend
    class API,APP,DOMAIN backend
    class DATA,DB storage
```

The API connects the parts through dependency injection. Application calls interfaces for storage and password hashing. Domain holds the task rules and can run without the web server or the database.

### Follow one task update

```mermaid
sequenceDiagram
    participant UI as Angular
    participant API as Task controller
    participant App as Application
    participant DB as PostgreSQL through Npgsql

    UI->>API: PUT /api/tasks/{id} with session cookie and CSRF header
    API->>API: Check the session and token, then read the account ID
    API->>App: Update the task using the account ID
    App->>App: Check the title, description, status and date
    App->>DB: Update where owner_id and task id both match
    DB-->>App: Number of rows updated
    App-->>API: Task updated or missing
    API-->>UI: 204 on success, 404 when no task matches
```

On a valid update, both the owner ID and task ID must match. That is why another user's task and a missing task give the same `404` response.

### Why these choices

| Decision | Reason |
| --- | --- |
| **One ASP.NET Core host with two sets of routes** | The account and task controllers have clear roles and share one local setup. This is the project's interpretation of the exercise's “second API” wording. ASP.NET Core MVC serves the API, and Angular renders the pages. |
| **PostgreSQL and Npgsql** | Parameterised SQL makes ownership checks visible in each query. The account table has a unique email, and the task table has a foreign key to its owner. The project uses Npgsql directly and calls use cases through normal methods. |
| **A same-origin session cookie** | The account controller uses ASP.NET Core Identity password hashing and an HTTP-only cookie. Angular sends an antiforgery header on write requests, and ASP.NET Core checks it. The cookie stays valid for up to eight hours, and logout clears it from the browser. |
| **Simple Angular state** | Standalone pages use reactive forms and local signals. One form handles task creation and editing. A route guard guides navigation, and the API checks access on every protected request. |
| **A calendar date for due dates** | A due date represents a day. The API uses `DateOnly` with `YYYY-MM-DD` and accepts past dates so you can record overdue work. |

## API and rules

| Route | Expected response |
| --- | --- |
| `GET /api/auth/csrf` | `204` and a cookie for the request token. Get a new token after changing identity. |
| `POST /api/auth/register` | `201` on success or `409` for an email already in use. |
| `POST /api/auth/login` | `204` and a session cookie or `401` for invalid credentials. |
| `GET /api/auth/me` | `200` with the signed-in account. |
| `POST /api/auth/logout` | `204` and clears the session cookie. |
| `GET /api/tasks` | `200` with the account's tasks ordered by due date and ID. |
| `GET /api/tasks/{id}` | `200` with the task or `404`. |
| `POST /api/tasks` | `201` with the new task and its location. |
| `PUT /api/tasks/{id}` | `204` on success or `404` when no task matches. |
| `DELETE /api/tasks/{id}` | `204` on success or `404` when no task matches. |

Task routes, account details and logout require a session. Invalid task fields return `400` with field errors. Titles and descriptions are required after trimming and have limits of 120 and 2,000 characters. New tasks start as `Pending`. An edit can set `Pending`, `InProgress` or `Completed`. Registration requires a valid email of up to 254 characters and a password of 12 to 128 characters.

## Run the tests

Run the .NET build and tests from the repository root.

```sh
dotnet build backend/TaskManager.slnx
dotnet test backend/TaskManager.slnx
```

Use a **disposable database** for the PostgreSQL and HTTP checks. Apply the SQL script and point the API and `TEST_POSTGRES` at that database. The HTTP check creates two test accounts on each run.

```sh
TEST_POSTGRES="$ConnectionStrings__Tasks" dotnet test backend/TaskManager.slnx
python3 tests/http_smoke.py
```

Build and test Angular in the frontend directory.

```sh
cd frontend
npm ci
npm run build
npm test -- --watch=false
```

The .NET tests cover rules and selected controller actions. The integration and HTTP tests check the real database, authentication and task ownership. The Angular tests cover form validation, dashboard totals, the mobile editor and retrying a failed save.

## Code review guide

- Start with [TasksController.cs](backend/src/TaskManager.Api/TasksController.cs) to see where the account ID comes from. Follow it into [PostgresTaskStore.cs](backend/src/TaskManager.Infrastructure/PostgresTaskStore.cs) to see how the SQL limits each operation to that account.
- Open [TaskPage](frontend/src/app/task-page.ts) to see how the UI uses the same form for creating and editing a task.
- See [GENAI.md](GENAI.md) for the prompts, code samples, design work, test results and the difference between the early TDD cycles and later regression coverage.

The app is set up for a local demo. A public deployment would need a shared HTTPS origin and persistent data protection keys. Account recovery, email verification, login rate limits and server-side session revocation are outside this exercise.
