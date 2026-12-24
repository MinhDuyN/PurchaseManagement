using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using PurchaseManagement.Shared.Exceptions;
using PurchaseManagement.Shared.Responses;

namespace PurchaseManagement.API.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger)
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
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(
                    ex,
                    "An exception occurred after the response started.");

                throw;
            }

            await HandleExceptionAsync(context, ex);

            // Lỗi nghiệp vụ (4xx) là kết quả bình thường, chỉ 5xx mới là sự cố.
            if (context.Response.StatusCode >= 500)
            {
                _logger.LogError(
                    ex,
                    "Unhandled exception while processing {Method} {Path}",
                    context.Request.Method,
                    context.Request.Path);
            }
            else
            {
                _logger.LogWarning(
                    "Request {Method} {Path} was rejected: {ExceptionType} - {Reason}",
                    context.Request.Method,
                    context.Request.Path,
                    ex.GetType().Name,
                    ex.Message);
            }
        }
    }

    private static bool IsUniqueConstraintViolation(Exception exception)
    {
        for (Exception? current = exception;
            current != null;
            current = current.InnerException)
        {
            if (current is SqlException sqlException &&
                (sqlException.Number == 2601 ||
                 sqlException.Number == 2627))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task HandleExceptionAsync(
        HttpContext context,
        Exception exception)
    {
        context.Response.ContentType = "application/json";

        HttpStatusCode statusCode;
        ApiResponse<object> response;

        switch (exception)
        {
            case ValidationException validationException:
                {
                    statusCode = HttpStatusCode.BadRequest;

                    var validationErrors = validationException.Errors
                        .Select(error => new ValidationErrorResponse
                        {
                            Field = error.PropertyName,
                            ErrorCode = string.IsNullOrWhiteSpace(error.ErrorCode)
                                ? "VALIDATION_ERROR"
                                : error.ErrorCode,
                            Message = error.ErrorMessage
                        })
                        .ToList();

                    var errors = validationErrors
                        .Select(error => error.Message)
                        .Distinct()
                        .ToList();

                    response = ApiResponse<object>.FailureResponse(
                        message: "Validation failed",
                        errors: errors,
                        errorCode: "VALIDATION_FAILED",
                        validationErrors: validationErrors);

                    break;
                }

            case NotFoundException notFoundException:
                {
                    statusCode = HttpStatusCode.NotFound;

                    response = ApiResponse<object>.FailureResponse(
                        notFoundException.Message,
                        errorCode: notFoundException.ErrorCode);

                    break;
                }

            case DbUpdateConcurrencyException:
                {
                    statusCode = HttpStatusCode.Conflict;

                    response = ApiResponse<object>.FailureResponse(
                        "The record was changed by another request. Please reload and try again.",
                        errorCode: "CONCURRENCY_CONFLICT");

                    break;
                }

            case DbUpdateException dbUpdateException
                when IsUniqueConstraintViolation(dbUpdateException):
            case SqlException sqlException
                when IsUniqueConstraintViolation(sqlException):
                {
                    statusCode = HttpStatusCode.Conflict;

                    response = ApiResponse<object>.FailureResponse(
                        "A record with the same unique value already exists.",
                        errorCode: "UNIQUE_CONSTRAINT_VIOLATION");

                    break;
                }

            case ConflictException conflictException:
                {
                    statusCode = HttpStatusCode.Conflict;

                    response = ApiResponse<object>.FailureResponse(
                        conflictException.Message,
                        errorCode: conflictException.ErrorCode);

                    break;
                }

            case BusinessRuleException businessRuleException:
                {
                    statusCode = HttpStatusCode.BadRequest;

                    response = ApiResponse<object>.FailureResponse(
                        businessRuleException.Message,
                        errorCode: businessRuleException.ErrorCode);

                    break;
                }

            case ForbiddenException forbiddenException:
                {
                    statusCode = HttpStatusCode.Forbidden;

                    response = ApiResponse<object>.FailureResponse(
                        forbiddenException.Message,
                        errorCode: forbiddenException.ErrorCode);

                    break;
                }

            case UnauthorizedException unauthorizedException:
                {
                    statusCode = HttpStatusCode.Unauthorized;

                    response = ApiResponse<object>.FailureResponse(
                        unauthorizedException.Message,
                        errorCode: unauthorizedException.ErrorCode);

                    break;
                }

            case UnauthorizedAccessException:
                {
                    statusCode = HttpStatusCode.Unauthorized;

                    response = ApiResponse<object>.FailureResponse(
                        "Current user is not available.",
                        errorCode: "UNAUTHORIZED");

                    break;
                }

            default:
                {
                    statusCode = HttpStatusCode.InternalServerError;

                    response = ApiResponse<object>.FailureResponse(
                        message: "An unexpected error occurred. Please try again later.",
                        errorCode: "INTERNAL_SERVER_ERROR");

                    break;
                }
        }

        context.Response.StatusCode = (int)statusCode;

        var json = JsonSerializer.Serialize(response, JsonOptions);

        await context.Response.WriteAsync(json);
    }
}
