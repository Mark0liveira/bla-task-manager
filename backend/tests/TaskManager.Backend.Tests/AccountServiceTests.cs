using TaskManager.Application;
using TaskManager.Domain;
using TaskManager.Infrastructure;

namespace TaskManager.Backend.Tests;

public sealed class AccountServiceTests
{
    [Fact]
    public async Task Register_NormalisesEmailAndStoresAHash()
    {
        var store = new AccountStore();
        var service = new AccountService(store, new IdentityPasswords());
        const string password = "a test passphrase";

        Assert.True(await service.Register("  Alex@EXAMPLE.TEST ", password, default));
        Assert.Equal("alex@example.test", store.Account!.Email);
        Assert.NotEqual(password, store.Account.PasswordHash);
        Assert.NotNull(await service.SignIn("ALEX@example.test", password, default));
        Assert.Null(await service.SignIn("alex@example.test", "invalid password", default));
        Assert.Null(await service.SignIn("missing@example.test", password, default));
    }

    [Fact]
    public async Task Register_RejectsInvalidInputBeforeWriting()
    {
        var store = new AccountStore();
        var service = new AccountService(store, new IdentityPasswords());

        var error = await Assert.ThrowsAsync<InputValidationException>(() =>
            service.Register("Alex <alex@example.test>", "short", default));

        Assert.Contains("email", error.Errors.Keys);
        Assert.Contains("password", error.Errors.Keys);
        Assert.Null(store.Account);
    }

    private sealed class AccountStore : IAccountStore
    {
        public Account? Account { get; private set; }

        public Task<bool> Insert(Account account, CancellationToken cancellationToken)
        {
            Account = account;
            return Task.FromResult(true);
        }

        public Task<Account?> Find(string email, CancellationToken cancellationToken)
            => Task.FromResult(Account?.Email == email ? Account : null);
    }
}
