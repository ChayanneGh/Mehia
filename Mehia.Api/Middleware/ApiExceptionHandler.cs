using System.Diagnostics;
using Mehia.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Api.Middleware;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException)
        {
            logger.LogInformation("Request was canceled by the client: {Path}", httpContext.Request.Path);
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var (statusCode, title, detail) = exception switch
        {
            NotFoundDomainException => (StatusCodes.Status404NotFound, "Not Found", exception.Message),
            ConflictDomainException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            BusinessRuleException => (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
            ArgumentException => (StatusCodes.Status400BadRequest, "Bad Request", exception.Message),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflict", "Conflicto al guardar los datos."),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "Ocurrió un error interno al procesar la solicitud.")
        };

        if (statusCode >= 500)
            logger.LogError(exception, "Unhandled API exception: {Title} {Path}", title, httpContext.Request.Path);
        else
            logger.LogWarning(exception, "Handled API exception: {Title} {Path}", title, httpContext.Request.Path);

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Type = statusCode switch
            {
                StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                _ => "https://tools.ietf.org/html/rfc9110#section-15.6.1"
            }
        };

        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            problem,
            (System.Text.Json.JsonSerializerOptions?)null,
            "application/problem+json",
            cancellationToken);

        return true;
    }
}
