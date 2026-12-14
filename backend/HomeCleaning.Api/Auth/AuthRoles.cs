namespace HomeCleaning.Api.Auth;

/// <summary>Ten vai tro dung trong [Authorize(Roles = ...)]. Phai trung voi ten enum UserRole.</summary>
public static class AuthRoles
{
    public const string Customer = "Customer";
    public const string Worker = "Worker";
    public const string Admin = "Admin";
}
