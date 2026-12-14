using HomeCleaning.Application.Interfaces;
using HomeCleaning.Core.Entities;
using Microsoft.AspNetCore.Identity;

namespace HomeCleaning.Infrastructure.Security;

/// <summary>Bam mat khau bang PasswordHasher cua ASP.NET Core Identity (PBKDF2, co salt).</summary>
public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(new User(), password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(new User(), hash, password) != PasswordVerificationResult.Failed;
}
