using System.Security.Claims;

namespace HomeCleaning.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id nguoi dung lay tu claim "sub" cua JWT. Chi goi trong action da [Authorize].</summary>
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("sub");
        return int.TryParse(value, out var id)
            ? id
            : throw new InvalidOperationException("Token khong co claim 'sub' hop le.");
    }
}
