using KRT.BANK.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace KRT.BANK.Api.ExceptionHandling;

internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            NotFoundException ex => CreateProblem(httpContext, StatusCodes.Status404NotFound, "Not Found", ex.Message),
            ConflictException ex => CreateProblem(httpContext, StatusCodes.Status409Conflict, "Conflict", ex.Message),
            AppException ex => CreateProblem(httpContext, ex.StatusCode, "Application Error", ex.Message),
            ArgumentException ex => CreateProblem(httpContext, StatusCodes.Status400BadRequest, "Bad Request", ex.Message),
            _ => CreateProblem(httpContext, StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred")
        };

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception, "Handled application exception processing {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }

    private static ProblemDetails CreateProblem(HttpContext httpContext, int statusCode, string title, string detail) =>
        new()
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
}
