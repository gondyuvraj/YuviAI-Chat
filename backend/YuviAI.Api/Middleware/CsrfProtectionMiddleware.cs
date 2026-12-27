using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using YuviAI.Application.Common.Options;

namespace YuviAI.Api.Middleware;

// Double-submit cookie + Origin check for refresh and logout routes.
public sealed class CsrfProtectionMiddleware(
    RequestDelegate next,
    IOptions<CorsOptions> corsOptions)
{
    public const string CsrfCookieName = "yuviai_csrf";
    public const string CsrfHeaderName = "X-CSRF-Token";

    private static readonly PathString RefreshPath = new("/api/v1/auth/refresh");
    private static readonly PathString LogoutPath = new("/api/v1/auth/logout");

    private readonly HashSet<string> _allowedOrigins = new(
        corsOptions.Value.AllowedOrigins.Select(o => o.TrimEnd('/')),
        StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (HttpMethods.IsPost(context.Request.Method) &&
            (context.Request.Path.Equals(RefreshPath, StringComparison.OrdinalIgnoreCase) ||
             context.Request.Path.Equals(LogoutPath, StringComparison.OrdinalIgnoreCase)))
        {
            // 1. Validate Origin header when sent by a browser
            var origin = context.Request.Headers.Origin.ToString().TrimEnd('/');
            if (!string.IsNullOrEmpty(origin) && !_allowedOrigins.Contains(origin))
            {
                await RejectAsync(context, "Request origin is not allowed.", "csrf_origin_rejected");
                return;
            }

            // 2. Validate double-submit CSRF cookie matches X-CSRF-Token header in constant time
            var cookieToken = context.Request.Cookies[CsrfCookieName];
            var headerToken = context.Request.Headers[CsrfHeaderName].ToString();

            if (string.IsNullOrEmpty(cookieToken) || string.IsNullOrEmpty(headerToken) ||
                !ConstantTimeEquals(cookieToken, headerToken))
            {
                await RejectAsync(context, "Invalid or missing CSRF token.", "csrf_token_invalid");
                return;
            }
        }

        await next(context);
    }

    private static bool ConstantTimeEquals(string a, string b)
    {
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return bytesA.Length == bytesB.Length && CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }

    private static async Task RejectAsync(HttpContext context, string detail, string errorCode)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Forbidden",
            Detail = detail,
            Type = "https://httpstatuses.com/403",
            Instance = context.Request.Path
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }
}
