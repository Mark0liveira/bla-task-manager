using TaskManager.Application;
using TaskManager.Domain;

namespace TaskManager.Api;

internal static class DemoData
{
    private const string DemoPassword = "LocalDemo2026!";

    public static async Task Seed(AccountService accounts, TaskService tasks)
    {
        await SeedAccount(accounts, tasks, "alex@example.test", "Prepare the weekly review", "List open items before Friday.");
        await SeedAccount(accounts, tasks, "sam@example.test", "Review the budget", "Check the project estimates.");
    }

    private static async Task SeedAccount(AccountService accounts, TaskService tasks, string email,
        string title, string description)
    {
        var created = await accounts.Register(email, DemoPassword, CancellationToken.None);
        var account = await accounts.SignIn(email, DemoPassword, CancellationToken.None)
            ?? throw new InvalidOperationException($"The address {email} is in use by another account.");
        if (created || (await tasks.List(account.Id, CancellationToken.None)).Count == 0)
        {
            await tasks.Create(account.Id, new WorkItemInput(title, description, null, "2027-01-15"),
                CancellationToken.None);
        }
    }
}
