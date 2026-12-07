namespace PurchaseManagement.Shared.Responses;

public class ApiResponse<T>
{
    public bool Success { get; set; }

    public T? Data { get; set; }

    public string? Message { get; set; }

    public object? Pagination { get; set; }

    public IEnumerable<string>? Errors { get; set; }

    public string? ErrorCode { get; set; }

    public IEnumerable<ValidationErrorResponse>? ValidationErrors { get; set; }

    public static ApiResponse<T> SuccessResponse(
        T? data,
        string? message = null,
        object? pagination = null)
    {
        return new ApiResponse<T>
        {
            Success = true,
            Data = data,
            Message = message,
            Pagination = pagination
        };
    }

    public static ApiResponse<T> FailureResponse(
        string message,
        IEnumerable<string>? errors = null,
        string? errorCode = null,
        IEnumerable<ValidationErrorResponse>? validationErrors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Errors = errors,
            ErrorCode = errorCode,
            ValidationErrors = validationErrors
        };
    }
}