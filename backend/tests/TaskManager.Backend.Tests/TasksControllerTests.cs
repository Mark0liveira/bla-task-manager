using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api;
using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Backend.Tests;

public sealed class TasksControllerTests
{
    private readonly Guid ownerId = Guid.NewGuid();
    private readonly RecordingTaskStore store = new();

    [Fact]
    public async Task Create_AssignsOwnerFromIdentityAndReturnsLocation()
    {
        var controller = CreateController();
        var result = await controller.Create(new("Title", "Description", null, "2020-01-01"), default);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var task = Assert.IsType<TasksController.TaskResponse>(created.Value);
        Assert.Equal("Get", created.ActionName);
        Assert.Equal(task.Id, created.RouteValues!["id"]);
        Assert.Equal(ownerId, store.Saved!.OwnerId);
        Assert.Equal("Pending", task.Status);
    }

    [Fact]
    public async Task Get_ReturnsNotFoundForMissingTaskAndScopesLookup()
    {
        var controller = CreateController();
        var id = Guid.NewGuid();

        Assert.IsType<NotFoundResult>(await controller.Get(id, default));
        Assert.Equal(ownerId, store.LookupOwner);
        Assert.Equal(id, store.LookupId);
    }

    [Theory]
    [InlineData(true, typeof(NoContentResult))]
    [InlineData(false, typeof(NotFoundResult))]
    public async Task Update_ScopesTheChangeAndReportsWhetherATaskWasUpdated(
        bool changed, Type expectedResultType)
    {
        store.ChangeResult = changed;
        var controller = CreateController();
        var id = Guid.NewGuid();

        var result = await controller.Update(id, new("Revised title", "Description", "Completed", "2020-01-01"), default);

        Assert.IsType(expectedResultType, result);
        Assert.NotNull(store.Updated);
        Assert.Equal(ownerId, store.Updated.OwnerId);
        Assert.Equal(id, store.Updated.Id);
        Assert.Equal("Revised title", store.Updated.Title);
        Assert.Equal(WorkStatus.Completed, store.Updated.Status);
    }

    [Theory]
    [InlineData(true, typeof(NoContentResult))]
    [InlineData(false, typeof(NotFoundResult))]
    public async Task Delete_ScopesTheChangeAndReportsWhetherATaskWasDeleted(
        bool changed, Type expectedResultType)
    {
        store.ChangeResult = changed;
        var controller = CreateController();
        var id = Guid.NewGuid();

        var result = await controller.Delete(id, default);

        Assert.IsType(expectedResultType, result);
        Assert.Equal(ownerId, store.DeleteOwner);
        Assert.Equal(id, store.DeleteId);
    }

    private TasksController CreateController()
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, ownerId.ToString())]));
        return new TasksController(new TaskService(store))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
        };
    }

    private sealed class RecordingTaskStore : ITaskStore
    {
        public WorkItem? Saved { get; private set; }
        public Guid LookupOwner { get; private set; }
        public Guid LookupId { get; private set; }
        public bool ChangeResult { get; set; }
        public WorkItem? Updated { get; private set; }
        public Guid DeleteOwner { get; private set; }
        public Guid DeleteId { get; private set; }

        public Task Insert(WorkItem task, CancellationToken cancellationToken)
        {
            Saved = task;
            return Task.CompletedTask;
        }

        public Task<WorkItem?> Find(Guid ownerId, Guid id, CancellationToken cancellationToken)
        {
            LookupOwner = ownerId;
            LookupId = id;
            return Task.FromResult<WorkItem?>(null);
        }

        public Task<IReadOnlyList<WorkItem>> List(Guid ownerId, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<bool> Update(WorkItem task, CancellationToken cancellationToken)
        {
            Updated = task;
            return Task.FromResult(ChangeResult);
        }

        public Task<bool> Delete(Guid ownerId, Guid id, CancellationToken cancellationToken)
        {
            DeleteOwner = ownerId;
            DeleteId = id;
            return Task.FromResult(ChangeResult);
        }
    }
}
