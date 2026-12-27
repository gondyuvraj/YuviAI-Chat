namespace YuviAI.Application.Common;

public sealed class AppException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public AppException(string message, int statusCode = 400, string errorCode = "bad_request")
        : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }

    public static AppException BadRequest(string message, string code = "bad_request")
        => new(message, 400, code);

    public static AppException Unauthorized(string message = "Authentication is required.", string code = "unauthorized")
        => new(message, 401, code);

    public static AppException Forbidden(string message = "You do not have permission to perform this action.", string code = "forbidden")
        => new(message, 403, code);

    public static AppException NotFound(string message = "The requested resource was not found.", string code = "not_found")
        => new(message, 404, code);

    public static AppException Conflict(string message, string code = "conflict")
        => new(message, 409, code);

    public static AppException TooManyRequests(string message, string code = "rate_limited")
        => new(message, 429, code);

    public static AppException ServiceUnavailable(string message, string code = "service_unavailable")
        => new(message, 503, code);
}
