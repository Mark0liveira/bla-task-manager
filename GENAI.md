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

### Remaining scope

The task model, title length limit, HTTP validation responses, authenticated ownership, CRUD endpoints, persistence, and Angular remain future increments. This record covers the scaffold and first domain rule. Marcos's code review is pending.

## Full-stack implementation

**English translation of the follow-up request.**

> I’m short on time to do the exercise, so follow what I proposed!

The proposal was supplied as a separate Portuguese document. It authorised continuing from the existing scaffold through implementation, tests, documentation and GitHub publication. The exercise had not been submitted.

**Implementation instruction written by Codex before coding.** Keep the existing layers and title rule. Add tests for task field limits, calendar dates and valid statuses. Implement owner-scoped task operations with PostgreSQL and separate account storage. Use a same-origin session cookie with CSRF protection. Build and test the Angular flows against the API. Record observed results and prepare a reproducible demo.
