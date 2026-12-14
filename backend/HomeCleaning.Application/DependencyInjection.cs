using HomeCleaning.Application.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace HomeCleaning.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AccountService>();
        return services;
    }
}
