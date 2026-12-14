using HomeCleaning.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace HomeCleaning.Api.Errors;

/// <summary>AppException -> ProblemDetails dung ma loi. Loi khac -> 500 chung (khong lo chi tiet), chi ghi log.</summary>
public class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;

    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is AppException app)
        {
            await ProblemResponses.WriteAsync(http, app.StatusCode, app.Code, app.Message);
            return true;
        }

        _logger.LogError(exception, "Loi khong xu ly duoc tai {Path}", http.Request.Path);
        await ProblemResponses.WriteAsync(http, 500, "INTERNAL_ERROR", "Hệ thống đang gặp lỗi. Vui lòng thử lại sau.");
        return true;
    }
}
