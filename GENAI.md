# GenAI development record

## First backend increment

**Tool.** OpenAI Codex in the local workspace.

**Confirmed English translation of a prompt originally written in Portuguese.**

> Let’s start the implementation by following the initial prompt in PLAN.md. Create the backend scaffold, use TDD to verify that the task title is required, and stop so I can review it before we continue.

**Context.** The request referred to the initial prompt draft in the local planning notes. It provided the target architecture and limited this increment to the backend scaffold and the required-title rule. The installed SDK was .NET 10.0.102.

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

## Figma redesign

The following prompts are English translations of requests originally written in Portuguese.

### Design request

> First, create a project in Figma so we can use the Figma MCP connection. I want you to improve the layout and send me a screenshot. Once I approve it, implement the design using the connected Figma MCP. Please do this now.

The workspace reference has been omitted. Codex used the Figma MCP connection to create an editable design file with desktop and mobile task screens, plus sign-in and registration screens. Codex shared screenshots from Figma. Marcos approved the design before work began on the frontend.

### Implementation request

> The design looks good. You can now implement it using the MCP connection to that Figma project. Follow the frontend best practices we agreed on at the start of the exercise.

Codex read the approved frames through the Figma MCP and adapted the layout to the existing standalone Angular pages and reactive forms. The dashboard counts use tasks returned by the API. On mobile, the add button opens the same task form used on desktop. The icons exported from Figma and the fonts are served locally by the frontend.

### Documentation request

> Please add the prompt where I asked to connect to the Figma project through MCP to our Markdown history. Leave out the credentials. Record the Figma design and its implementation, with the prompts and their results, so we can track the work.

This entry records the design request, approval, implementation request and results. Account details and connection information have been omitted.

### Verification

The new dashboard tests first failed because the counts and the mobile add control were missing. After implementation, `npm test -- --watch=false` passed all four Angular tests, and `npm run build` succeeded.

A clean frontend install with `npm ci` also passed. The first mobile browser check showed that focus could be lost after saving because the add button was still disabled. Codex moved the focus restoration until after the task list refreshed and the button was available again.

The final Edge check passed at 1296 px and 390 px. It covered registration, login, the empty state, validation, creating and editing tasks, status totals, reload, keyboard focus in the mobile editor, both choices in the deletion prompt, and logout. The exported SVGs loaded and the browser reported no errors or warnings during those flows.

## Regression coverage after implementation

**English translation of the follow-up request.** The request referred to the three coverage gaps discussed in the code review.

> Please go ahead and add the regression tests we discussed to improve coverage. Record the work in our Markdown history and write a clear prompt for this step.

**Implementation instruction written by Codex before editing.**

> Add regression tests for the existing task update and delete actions. Verify that each action passes the authenticated account ID and task ID to the store and returns 204 for a successful change or 404 when no task was changed. Extend the HTTP checks to verify that registration, sign-in and sign-out require the antiforgery header. Check that a rejected sign-in leaves the client signed out and a rejected sign-out leaves the session active. In Angular, verify that a failed save preserves the form values, shows the error and allows a retry. Use the existing test tools and run the suites against a disposable PostgreSQL database. Report which checks passed. If a test exposes a defect, record the observed failure and the correction before reporting a TDD cycle.

### Results

Codex added four xUnit cases for update and delete, expanded the HTTP checks for antiforgery on account actions, and added an Angular test for retrying a failed save. These checks target behaviour that was already implemented. They passed on their first run against that implementation, so this increment is regression coverage.

| Verification | Observed result |
| --- | --- |
| `dotnet build backend/TaskManager.slnx --no-restore -m:1 --disable-build-servers` | Build succeeded with zero warnings and zero errors. |
| `dotnet test backend/TaskManager.slnx --no-build -m:1 --disable-build-servers` | All 23 cases passed, including the PostgreSQL integration test. |
| `python3 tests/http_smoke.py` | Passed against a freshly migrated, disposable PostgreSQL database. Account actions rejected requests without the antiforgery header, and the session stayed in the expected state. |
| `npm test -- --watch=false` | All five tests passed, including save failure and retry. |
| `npm run build` | Angular production build succeeded. |

## README refresh

**Short English translation of the documentation request.**

> Make the README easier for another developer to use. Show the running app and use simple diagrams to explain how it works and why we made the main architecture choices. Write it in clear B2 English.

Codex rewrote the README around a short demo, real screenshots, local setup and a code review guide. The diagrams show how the layers connect and how the account ID is used when a task is updated.

A local browser preview loaded all three screenshots, rendered both Mermaid diagrams and resolved all section links.

**Short English translation of the follow-up request.**

> Add the system design discussion to the README and make the text shorter.

The follow-up grouped the main trade-offs next to the architecture diagrams and kept the local setup, demo and test commands easy to find.
