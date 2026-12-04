namespace CAR.Application.Exceptions;

public sealed class CarOperationException : Exception
{
    public CarOperationException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }
    public string Code { get; }

    public static CarOperationException BadRequest(string message) =>
        new(400, "VALIDATION_FAILED", message);

    public static CarOperationException Forbidden() =>
        new(403, "FORBIDDEN", "You are not allowed to perform this action.");

    public static CarOperationException NotFound() =>
        new(404, "NOT_FOUND", "The requested CAR was not found.");

    public static CarOperationException Conflict(string message) =>
        new(409, "CONFLICT", message);
}
