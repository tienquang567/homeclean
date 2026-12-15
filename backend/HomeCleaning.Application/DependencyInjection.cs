using HomeCleaning.Application.Auth;
using HomeCleaning.Application.Bookings;
using HomeCleaning.Application.Catalog;
using HomeCleaning.Application.Users;
using HomeCleaning.Application.Wallet;
using HomeCleaning.Application.Workers;
using Microsoft.Extensions.DependencyInjection;

namespace HomeCleaning.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AccountService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<AdminCatalogService>();
        services.AddScoped<WorkerProfileService>();
        services.AddScoped<AdminWorkerService>();
        services.AddScoped<CustomerBookingService>();
        services.AddScoped<WorkerJobService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<BookingExpiryService>();
        services.AddScoped<AdminBookingService>();
        services.AddScoped<NearbyWorkerService>();
        services.AddScoped<AdminUserService>();
        services.AddScoped<WalletService>();
        services.AddScoped<AdminWalletService>();
        return services;
    }
}
