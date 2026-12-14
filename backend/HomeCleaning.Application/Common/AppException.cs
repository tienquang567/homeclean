namespace HomeCleaning.Application.Common;

/// <summary>
/// Loi nghiep vu co ma (code) de frontend hien thong bao tieng Viet. Api doi thanh ProblemDetails (D23).
/// </summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public AppException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static AppException BadRequest(string code, string message) => new(400, code, message);
    public static AppException Unauthorized(string code, string message) => new(401, code, message);
    public static AppException Forbidden(string code, string message) => new(403, code, message);
    public static AppException NotFound(string message) => new(404, "NOT_FOUND", message);
    public static AppException Conflict(string code, string message) => new(409, code, message);
}
