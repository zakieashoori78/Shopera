
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shopera.Domain.Common;
using Shopera.Application.Common;

namespace Shopera.Api.ExceptionHandling;

/// <summary>
/// Converts expected application failures into safe RFC 9457 Problem Details.
/// </summary>
public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            logger.LogError(
                exception,
                "An exception occurred after the response started.");

            return false;
        }

        if (exception is OperationCanceledException &&
            httpContext.RequestAborted.IsCancellationRequested)
        {
            return false;
        }

        var (status, title, detail, errors, logLevel) = exception switch
        {
            ValidationException validationException =>
                (
                    StatusCodes.Status400BadRequest,
                    "Validation failed",
                    "One or more validation errors occurred.",
                    (IDictionary<string, string[]>?)validationException.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(
                            group => group.Key,
                            group => group
                                .Select(error => error.ErrorMessage)
                                .Distinct()
                                .ToArray()),
                    LogLevel.Information
                ),

            DomainException domainException =>
                (
                    StatusCodes.Status422UnprocessableEntity,
                    "Business rule violation",
                    domainException.Message,
                    (IDictionary<string, string[]>?)null,
                    LogLevel.Information
                ),

            KeyNotFoundException =>
                (
                    StatusCodes.Status404NotFound,
                    "Resource not found",
                    "The requested resource could not be found.",
                    (IDictionary<string, string[]>?)null,
                    LogLevel.Information
                ),

            UnauthorizedAccessException =>
                (
                    StatusCodes.Status403Forbidden,
                    "Forbidden",
                    "You are not allowed to perform this operation.",
                    (IDictionary<string, string[]>?)null,
                    LogLevel.Warning
                ),

            ConcurrencyException =>
                (
                    StatusCodes.Status409Conflict,
                    "Concurrency conflict",
                    "The resource was changed by another request. Refresh the resource and try again.",
                    (IDictionary<string, string[]>?)null,
                    LogLevel.Warning
                ),

            _ =>
                (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred.",
                    "The request could not be completed.",
                    (IDictionary<string, string[]>?)null,
                    LogLevel.Error
                )
        };

        logger.Log(
            logLevel,
            exception,
            "Request failed with status {StatusCode}; trace {TraceId}; path {Path}",
            status,
            httpContext.TraceIdentifier,
            httpContext.Request.Path);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.com/{status}",
            Instance = httpContext.Request.Path
        };

        problem.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        if (httpContext.Request.Headers.TryGetValue(
            "X-Correlation-ID", out var correlationId))
        {
            problem.Extensions["correlationId"] =
                correlationId.ToString();
        }

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";

        var responseJson = JsonSerializer.Serialize(
            problem,
            JsonOptions);

        await httpContext.Response.WriteAsync(
            responseJson,
            cancellationToken);

        return true;
    }
}
