using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using YuviAI.Application.Common;

namespace YuviAI.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case ValidationException validationException:
                var errors = validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

                problem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation failed",
                    Detail = "One or more validation errors occurred.",
                    Type = "https://httpstatuses.com/400",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["errorCode"] = "validation_failed";
                break;

            case AppException appException:
                problem = new ProblemDetails
                {
                    Status = appException.StatusCode,
                    Title = GetTitle(appException.StatusCode),
                    Detail = appException.Message,
                    Type = $"https://httpstatuses.com/{appException.StatusCode}",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["errorCode"] = appException.ErrorCode;
                break;

            case OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested:
                logger.LogInformation("Request aborted by client: {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
                httpContext.Response.StatusCode = 499;
                return true;

            default:
                logger.LogError(exception, "Unhandled exception on {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);

                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal server error",
                    Detail = "An unexpected error occurred. Please try again later.",
                    Type = "https://httpstatuses.com/500",
                    Instance = httpContext.Request.Path
                };
                problem.Extensions["errorCode"] = "internal_error";
                break;
        }

        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    private static string GetTitle(int statusCode) => statusCode switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        429 => "Too many requests",
        503 => "Service unavailable",
        _ => "Request failed"
    };
}
