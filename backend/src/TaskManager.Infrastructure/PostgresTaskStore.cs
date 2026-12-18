using Npgsql;
using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Infrastructure;

public sealed class PostgresTaskStore(NpgsqlDataSource database) : ITaskStore
{
    public async Task<IReadOnlyList<WorkItem>> List(Guid ownerId, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT id, owner_id, title, description, status, due_date
            FROM tasks WHERE owner_id = $1 ORDER BY due_date, id
            """);
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = ownerId });

        var tasks = new List<WorkItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(Read(reader));
        }

        return tasks;
    }

    public async Task<WorkItem?> Find(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT id, owner_id, title, description, status, due_date
            FROM tasks WHERE owner_id = $1 AND id = $2
            """);
        AddIdentity(command, ownerId, id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    public async Task Insert(WorkItem task, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            INSERT INTO tasks (owner_id, id, title, description, status, due_date)
            VALUES ($1, $2, $3, $4, $5, $6)
            """);
        AddValues(command, task);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> Update(WorkItem task, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            UPDATE tasks SET title = $3, description = $4, status = $5, due_date = $6
            WHERE owner_id = $1 AND id = $2
            """);
        AddValues(command, task);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> Delete(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("DELETE FROM tasks WHERE owner_id = $1 AND id = $2");
        AddIdentity(command, ownerId, id);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static WorkItem Read(NpgsqlDataReader reader) => new(
        reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2), reader.GetString(3),
        Enum.Parse<WorkStatus>(reader.GetString(4)), reader.GetFieldValue<DateOnly>(5));

    private static void AddIdentity(NpgsqlCommand command, Guid ownerId, Guid id)
    {
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = ownerId });
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = id });
    }

    private static void AddValues(NpgsqlCommand command, WorkItem task)
    {
        AddIdentity(command, task.OwnerId, task.Id);
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = task.Title });
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = task.Description });
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = task.Status.ToString() });
        command.Parameters.Add(new NpgsqlParameter<DateOnly> { TypedValue = task.DueDate });
    }
}
