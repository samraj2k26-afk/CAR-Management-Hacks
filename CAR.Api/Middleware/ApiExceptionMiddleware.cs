using System.Net;
using CAR.Application.Common.Exceptions;
using CAR.Application.Common.Models;

namespace CAR.Api.Middleware;

public sealed class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse
            {
                Message = exception.Message,
                Errors = exception.Errors.ToDictionary(x => x.Key, x => x.Value),
            });
        }
        catch (AppException exception)
        {
            context.Response.StatusCode = (int)exception.StatusCode;
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse
            {
                Message = exception.Message,
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled request failure.");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse
            {
                Message = "An unexpected error occurred.",
            });
        }
    }
}
