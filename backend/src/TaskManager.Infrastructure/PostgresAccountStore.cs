using Npgsql;
using TaskManager.Application;

namespace TaskManager.Infrastructure;

public sealed class PostgresAccountStore(NpgsqlDataSource database) : IAccountStore
{
    public async Task<bool> Insert(Account account, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            INSERT INTO accounts (id, email, password_hash) VALUES ($1, $2, $3)
            ON CONFLICT (email) DO NOTHING
            """);
        command.Parameters.Add(new NpgsqlParameter<Guid> { TypedValue = account.Id });
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = account.Email });
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = account.PasswordHash });
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<Account?> Find(string email, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("SELECT id, email, password_hash FROM accounts WHERE email = $1");
        command.Parameters.Add(new NpgsqlParameter<string> { TypedValue = email });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new Account(reader.GetGuid(0), reader.GetString(1), reader.GetString(2));
    }
}
