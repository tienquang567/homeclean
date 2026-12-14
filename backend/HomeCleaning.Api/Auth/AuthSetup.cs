using System.Text;
using HomeCleaning.Api.Errors;
using HomeCleaning.Application.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace HomeCleaning.Api.Auth;

public static class AuthSetup
{
    /// <summary>Doc cau hinh Jwt va kiem tra Key da duoc dat (bi mat, khong nam trong repo).</summary>
    public static JwtOptions ReadJwtOptions(IConfiguration config)
    {
        var options = config.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(options.Key) || Encoding.UTF8.GetByteCount(options.Key) < 32)
        {
            throw new InvalidOperationException(
                "Thieu hoac qua ngan Jwt:Key (can >= 32 ky tu). Dat bang user-secrets, vi du: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<chuoi-ngau-nhien-dai>\" --project backend/HomeCleaning.Api");
        }
        return options;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, JwtOptions jwt)
    {
        services.AddMemoryCache();
        services.AddSingleton<ActiveUserCache>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // giu nguyen claim ngan "sub", "role" (D22)
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };

                options.Events = new JwtBearerEvents
                {
                    // Token hop le nhung tai khoan da bi khoa/xoa -> coi nhu chua dang nhap
                    OnTokenValidated = async context =>
                    {
                        var cache = context.HttpContext.RequestServices.GetRequiredService<ActiveUserCache>();
                        if (!int.TryParse(context.Principal?.FindFirst("sub")?.Value, out var userId)
                            || !await cache.IsActiveAsync(userId, context.HttpContext.RequestAborted))
                        {
                            context.Fail("Tai khoan khong con hoat dong.");
                        }
                    },
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        return ProblemResponses.WriteAsync(context.HttpContext, 401, "AUTH_REQUIRED",
                            "Vui lòng đăng nhập để tiếp tục.");
                    },
                    OnForbidden = context => ProblemResponses.WriteAsync(context.HttpContext, 403, "AUTH_FORBIDDEN",
                        "Bạn không có quyền thực hiện thao tác này.")
                };
            });

        services.AddAuthorization();
        return services;
    }
}
