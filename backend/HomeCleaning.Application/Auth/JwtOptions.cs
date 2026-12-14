namespace HomeCleaning.Application.Auth;

/// <summary>Cau hinh JWT. Key la bi mat: dat bang user-secrets hoac bien moi truong, khong commit (D22).</summary>
public class JwtOptions
{
    public string Issuer { get; set; } = "HomeCleaning";
    public string Audience { get; set; } = "HomeCleaning.Client";
    public string Key { get; set; } = string.Empty;
    public int Minutes { get; set; } = 60;
}
