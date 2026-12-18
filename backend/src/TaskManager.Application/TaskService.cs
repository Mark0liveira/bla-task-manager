using TaskManager.Domain;

namespace TaskManager.Application;

public interface ITaskStore
{
    Task<IReadOnlyList<WorkItem>> List(Guid ownerId, CancellationToken cancellationToken);
    Task<WorkItem?> Find(Guid ownerId, Guid id, CancellationToken cancellationToken);
    Task Insert(WorkItem task, CancellationToken cancellationToken);
    Task<bool> Update(WorkItem task, CancellationToken cancellationToken);
    Task<bool> Delete(Guid ownerId, Guid id, CancellationToken cancellationToken);
}

public sealed class TaskService(ITaskStore store)
{
    public Task<IReadOnlyList<WorkItem>> List(Guid ownerId, CancellationToken cancellationToken)
        => store.List(ownerId, cancellationToken);

    public Task<WorkItem?> Find(Guid ownerId, Guid id, CancellationToken cancellationToken)
        => store.Find(ownerId, id, cancellationToken);

    public async Task<WorkItem> Create(Guid ownerId, WorkItemInput input, CancellationToken cancellationToken)
    {
        var task = input.Validate(Guid.NewGuid(), ownerId, isNew: true);
        await store.Insert(task, cancellationToken);
        return task;
    }

    public Task<bool> Update(Guid ownerId, Guid id, WorkItemInput input, CancellationToken cancellationToken)
        => store.Update(input.Validate(id, ownerId, isNew: false), cancellationToken);

    public Task<bool> Delete(Guid ownerId, Guid id, CancellationToken cancellationToken)
        => store.Delete(ownerId, id, cancellationToken);
}
