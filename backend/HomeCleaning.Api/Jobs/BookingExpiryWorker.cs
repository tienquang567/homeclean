using HomeCleaning.Application.Bookings;

namespace HomeCleaning.Api.Jobs;

/// <summary>
/// Chay job het han don (D47): ngay khi khoi dong, sau do moi ExpiryJobMinutes phut.
/// Moi luot mot scope rieng (DbContext moi). Loi chi ghi log, khong lam sap API.
/// </summary>
public class BookingExpiryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly BookingOptions _options;
    private readonly ILogger<BookingExpiryWorker> _logger;

    public BookingExpiryWorker(IServiceScopeFactory scopes, BookingOptions options, ILogger<BookingExpiryWorker> logger)
    {
        _scopes = scopes;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Max(1, _options.ExpiryJobMinutes)));
        do
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<BookingExpiryService>().ExpireDueAsync(stoppingToken);
                if (count > 0)
                    _logger.LogInformation("Job het han: da chuyen {Count} don sang Expired.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Job het han don bi loi, se thu lai o luot sau.");
            }
        }
        while (await WaitNextAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitNextAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try
        {
            return await timer.WaitForNextTickAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
