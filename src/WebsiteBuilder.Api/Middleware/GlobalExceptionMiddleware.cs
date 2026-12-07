using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebsiteBuilder.Application.Common.Exceptions;
using WebsiteBuilder.Domain.Common;

namespace WebsiteBuilder.Api.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (statusCode, title, detail, extensions) = ex switch
        {
            AppValidationException vex => (
                HttpStatusCode.BadRequest,
                "Validation Failed",
                vex.Message,
                new Dictionary<string, object?> { ["errors"] = vex.Errors }),

            DomainException dex => (
                HttpStatusCode.BadRequest,
                "Domain Rule Violation",
                dex.Message,
                new Dictionary<string, object?> { ["code"] = dex.Code }),

            NotFoundException nfe => (
                HttpStatusCode.NotFound,
                "Resource Not Found",
                nfe.Message,
                null),

            ConflictException ce => (
                HttpStatusCode.Conflict,
                "Conflict",
                ce.Message,
                null),

            UnauthorizedException ue => (
                HttpStatusCode.Unauthorized,
                "Unauthorized",
                ue.Message,
                null),

            ForbiddenException fe => (
                HttpStatusCode.Forbidden,
                "Forbidden",
                fe.Message,
                null),

            _ => (
                HttpStatusCode.InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred while processing the request.",
                null)
        };

        if ((int)statusCode >= 500)
        {
            logger.LogError(ex, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Handled {ExceptionType} ({StatusCode}): {Message}", ex.GetType().Name, (int)statusCode, ex.Message);
        }

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (extensions is not null)
        {
            foreach (var (key, value) in extensions)
            {
                problem.Extensions[key] = value;
            }
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
