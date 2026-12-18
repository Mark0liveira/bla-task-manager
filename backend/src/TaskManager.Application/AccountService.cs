using System.Net.Mail;
using TaskManager.Domain;

namespace TaskManager.Application;

public sealed record Account(Guid Id, string Email, string PasswordHash);

public interface IAccountStore
{
    Task<bool> Insert(Account account, CancellationToken cancellationToken);
    Task<Account?> Find(string email, CancellationToken cancellationToken);
}

public interface IPasswords
{
    string Hash(string password);
    bool Verify(string? hash, string password);
}

public sealed class AccountService(IAccountStore store, IPasswords passwords)
{
    public Task<bool> Register(string? email, string? password, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var address = email?.Trim() ?? string.Empty;
        if (address.Length > 254 || !MailAddress.TryCreate(address, out var parsed) || parsed.Address != address)
        {
            errors["email"] = "Enter a valid email address.";
        }

        if (password is null || password.Length is < 12 or > 128)
        {
            errors["password"] = "Enter a password between 12 and 128 characters.";
        }

        if (errors.Count > 0)
        {
            throw new InputValidationException(errors);
        }

        var account = new Account(Guid.NewGuid(), address.ToLowerInvariant(), passwords.Hash(password!));
        return store.Insert(account, cancellationToken);
    }

    public async Task<Account?> SignIn(string? email, string? password, CancellationToken cancellationToken)
    {
        var address = email?.Trim().ToLowerInvariant();
        if (address is null || address.Length > 254 || password is null || password.Length is < 12 or > 128)
        {
            return null;
        }

        var account = await store.Find(address, cancellationToken);
        return passwords.Verify(account?.PasswordHash, password) ? account : null;
    }
}
