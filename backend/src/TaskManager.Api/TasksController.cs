using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Api;

[Authorize]
[ApiController]
[Route("api/tasks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TasksController(TaskService tasks) : ControllerBase
{
    private Guid OwnerId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var results = await tasks.List(OwnerId, cancellationToken);
        return Ok(results.Select(TaskResponse.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var task = await tasks.Find(OwnerId, id, cancellationToken);
        return task is null ? NotFound() : Ok(TaskResponse.From(task));
    }

    [HttpPost]
    public async Task<IActionResult> Create(TaskRequest input, CancellationToken cancellationToken)
    {
        var task = await tasks.Create(OwnerId, input.ToDomain(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskResponse.From(task));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, TaskRequest input, CancellationToken cancellationToken)
    {
        return await tasks.Update(OwnerId, id, input.ToDomain(), cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        return await tasks.Delete(OwnerId, id, cancellationToken) ? NoContent() : NotFound();
    }

    public sealed record TaskRequest(string? Title, string? Description, string? Status,
        [property: JsonPropertyName("due_date")] string? DueDate)
    {
        public WorkItemInput ToDomain() => new(Title, Description, Status, DueDate);
    }

    public sealed record TaskResponse(Guid Id, string Title, string Description, string Status,
        [property: JsonPropertyName("due_date")] DateOnly DueDate)
    {
        public static TaskResponse From(WorkItem task)
            => new(task.Id, task.Title, task.Description, task.Status.ToString(), task.DueDate);
    }
}
