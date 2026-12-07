namespace PurchaseManagement.Shared.Exceptions;

public class UnauthorizedException : Exception
{
    public string ErrorCode { get; }

    public UnauthorizedException(string message, string errorCode)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}