using Microsoft.AspNetCore.Identity;
using TaskManager.Application;

namespace TaskManager.Infrastructure;

public sealed class IdentityPasswords : IPasswords
{
    private readonly PasswordHasher<IdentityPasswords> hasher = new();
    private readonly string placeholderHash;

    public IdentityPasswords()
    {
        placeholderHash = Hash(Guid.NewGuid().ToString());
    }

    public string Hash(string password) => hasher.HashPassword(this, password);

    public bool Verify(string? hash, string password)
    {
        var result = hasher.VerifyHashedPassword(this, hash ?? placeholderHash, password);
        return hash is not null && result != PasswordVerificationResult.Failed;
    }
}
