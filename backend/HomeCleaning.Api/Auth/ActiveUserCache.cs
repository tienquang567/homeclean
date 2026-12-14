using HomeCleaning.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace HomeCleaning.Api.Auth;

/// <summary>
/// Moi request da dang nhap deu kiem tra tai khoan con hoat dong (IsActive), cache 60 giay de nhe DB (D13, D22).
/// Khi Admin khoa/mo tai khoan thi goi Invalidate(userId) de co hieu luc ngay.
/// </summary>
public class ActiveUserCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    private readonly IMemoryCache _cache;
    private readonly IServiceScopeFactory _scopes;

    public ActiveUserCache(IMemoryCache cache, IServiceScopeFactory scopes)
    {
        _cache = cache;
        _scopes = scopes;
    }

    public async Task<bool> IsActiveAsync(int userId, CancellationToken ct)
    {
        if (_cache.TryGetValue(Key(userId), out bool active)) return active;

        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        active = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive, ct);

        _cache.Set(Key(userId), active, Ttl);
        return active;
    }

    public void Invalidate(int userId) => _cache.Remove(Key(userId));

    private static string Key(int userId) => $"user-active:{userId}";
}
