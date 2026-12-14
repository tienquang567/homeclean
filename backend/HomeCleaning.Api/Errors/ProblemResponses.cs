using Microsoft.AspNetCore.Mvc;

namespace HomeCleaning.Api.Errors;

/// <summary>Tao/ghi loi theo chuan ProblemDetails + truong "code" (D23).</summary>
public static class ProblemResponses
{
    public static ProblemDetails Create(HttpContext http, int status, string code, string title)
    {
        var problem = new ProblemDetails { Status = status, Title = title };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = http.TraceIdentifier;
        return problem;
    }

    public static async Task WriteAsync(HttpContext http, int status, string code, string title)
    {
        http.Response.StatusCode = status;
        http.Response.ContentType = "application/problem+json";
        await http.Response.WriteAsJsonAsync(Create(http, status, code, title), (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
    }
}
