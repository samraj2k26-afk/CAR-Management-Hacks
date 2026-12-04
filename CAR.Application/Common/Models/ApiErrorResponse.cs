namespace CAR.Application.Common.Models;

public sealed class ApiErrorResponse
{
    public required string Message { get; init; }
    public IDictionary<string, string[]>? Errors { get; init; }
}
