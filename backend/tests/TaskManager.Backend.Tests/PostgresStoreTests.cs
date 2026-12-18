using Npgsql;
using TaskManager.Application;
using TaskManager.Domain;
using TaskManager.Infrastructure;

namespace TaskManager.Backend.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TEST_POSTGRES")))
        {
            Skip = "Set TEST_POSTGRES to a migrated, disposable PostgreSQL database.";
        }
    }
}

public sealed class PostgresStoreTests
{
    [PostgresFact]
    public async Task Stores_EnforceUniqueEmailAndScopeEveryTaskOperation()
    {
        await using var database = NpgsqlDataSource.Create(Environment.GetEnvironmentVariable("TEST_POSTGRES")!);
        var accounts = new PostgresAccountStore(database);
        var tasks = new PostgresTaskStore(database);
        var alice = NewAccount();
        var bob = NewAccount();
        var task = new WorkItem(Guid.NewGuid(), alice.Id, "Alice's task", "Initial description",
            WorkStatus.Pending, new DateOnly(2026, 12, 18));

        try
        {
            Assert.True(await accounts.Insert(alice, default));
            Assert.True(await accounts.Insert(bob, default));
            Assert.False(await accounts.Insert(alice with { Id = Guid.NewGuid() }, default));
            Assert.Equal(alice, await accounts.Find(alice.Email, default));

            await tasks.Insert(task, default);
            Assert.Equal(task, Assert.Single(await tasks.List(alice.Id, default)));
            Assert.Empty(await tasks.List(bob.Id, default));
            Assert.Null(await tasks.Find(bob.Id, task.Id, default));
            Assert.False(await tasks.Update(task with { OwnerId = bob.Id }, default));
            Assert.False(await tasks.Delete(bob.Id, task.Id, default));
            var edited = task with { Status = WorkStatus.Completed };
            Assert.True(await tasks.Update(edited, default));
            Assert.Equal(edited, await tasks.Find(alice.Id, task.Id, default));
            Assert.True(await tasks.Delete(alice.Id, task.Id, default));
            Assert.Null(await tasks.Find(alice.Id, task.Id, default));
        }
        finally
        {
            await tasks.Delete(alice.Id, task.Id, default);
            await using var command = database.CreateCommand("DELETE FROM accounts WHERE id IN ($1, $2)");
            command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = alice.Id });
            command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = bob.Id });
            await command.ExecuteNonQueryAsync();
        }
    }

    private static Account NewAccount()
    {
        var id = Guid.NewGuid();
        return new Account(id, $"{id:N}@example.test", "test hash placeholder");
    }
}
