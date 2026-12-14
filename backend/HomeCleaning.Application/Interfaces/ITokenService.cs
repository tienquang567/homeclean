using HomeCleaning.Core.Entities;

namespace HomeCleaning.Application.Interfaces;

/// <summary>Tao JWT (claim: sub = userId, role = vai tro).</summary>
public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateToken(User user);
}
