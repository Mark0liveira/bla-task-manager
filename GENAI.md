# GenAI development record

## First backend increment

**Tool.** OpenAI Codex in the local workspace.

**Confirmed English translation of a prompt originally written in Portuguese.**

> Let’s start the implementation by following the initial prompt in PLAN.md. Create the backend scaffold, use TDD to verify that the task title is required, and stop so I can review it before we continue.

**Context.** The request referred to the initial prompt draft in [PLAN.md](PLAN.md). It provided the target architecture and limited this increment to the backend scaffold and the required-title rule. The installed SDK was .NET 10.0.102.

### Generated code and refinement

Codex created the four backend projects and an xUnit project for domain tests. The initial `TaskTitle.Create` method was a stub that let the tests compile. The first test run showed that the stub accepted missing titles and kept surrounding whitespace. Codex then added trimming and validation inside the factory. This excerpt is from [TaskTitle.cs](backend/src/TaskManager.Domain/TaskTitle.cs).

```csharp
var title = value?.Trim();
if (string.IsNullOrEmpty(title))
{
    throw new ArgumentException("A task title is required.", nameof(value));
}

return new TaskTitle(title);
```

### Verification

| Step | Command | Observed result |
| --- | --- | --- |
| Before the rule | `dotnet test backend/tests/TaskManager.Domain.Tests --no-restore -m:1 --disable-build-servers` | Four failures. The stub accepted null, empty, and whitespace-only titles, and preserved whitespace around a valid title. |
| After the rule | `dotnet test backend/TaskManager.slnx --no-restore -m:1 --disable-build-servers` | Four tests passed. |
| Build | `dotnet build backend/TaskManager.slnx --no-restore -m:1 --disable-build-servers` | Build succeeded with zero warnings and zero errors. |

The workspace sandbox initially blocked the VSTest loopback connection. The reported test results came from runs that allowed that connection. Test dependencies were restored from the local NuGet cache with audit disabled for that invocation.

At this point the scaffold and the required-title rule were ready for review. The rest of the implementation followed in the next increment.

## Full-stack implementation

**English translation of the follow-up request.**

> I’m short on time to do the exercise, so follow what I proposed!

The proposal was supplied as a separate Portuguese document. It authorised continuing from the existing scaffold through implementation, tests, documentation and GitHub publication. The exercise had not been submitted.

**Implementation instruction written by Codex before coding.** Keep the existing layers and title rule. Add tests for task field limits, calendar dates and valid statuses. Implement owner-scoped task operations with PostgreSQL and separate account storage. Use a same-origin session cookie with CSRF protection. Build and test the Angular flows against the API. Record observed results and prepare a reproducible demo.

### Generated API and review

Codex added the [task controller](backend/src/TaskManager.Api/TasksController.cs), [task use cases](backend/src/TaskManager.Application/TaskService.cs) and [PostgreSQL adapter](backend/src/TaskManager.Infrastructure/PostgresTaskStore.cs). This update query pairs the task ID with the authenticated owner ID. The controller takes the owner from the session claim, and the adapter binds both IDs as SQL parameters.

```sql
UPDATE tasks SET title = $3, description = $4, status = $5, due_date = $6
WHERE owner_id = $1 AND id = $2
```

The title limit test first failed because 121 characters were accepted. After the limit was applied to the trimmed text, all six title cases passed. The first HTTP check against the scaffold returned 404 for the missing task route. After implementing the routes, the HTTP check found that the MVC antiforgery filter was registered without its supporting services. Registering those services fixed the failure. The next HTTP run checked that a missing CSRF header fails, that users cannot read, update or delete another account's tasks, and that a past due date is accepted.

The expanded backend suite passed 19 xUnit cases with the PostgreSQL integration test enabled. The HTTP checks passed against the running API and PostgreSQL. The Angular build and two form tests passed. Additional unit tests were added after the corresponding implementations. The human code review is pending.

The first Edge run exposed a missing favicon request. Adding the icon cleared that error. The final headless Edge run checked login, validation, create, reload, edit, account isolation and both choices in the deletion prompt at desktop and mobile widths. It reported no console warnings or errors on those paths. The browser run also checked the due date in the Pacific/Auckland time zone. The Angular toolchain moved from 21 to 22 after the first npm audit found advisories in the development tools. The final npm audit found zero known vulnerabilities.
