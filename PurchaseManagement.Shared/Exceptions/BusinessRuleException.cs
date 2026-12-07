namespace PurchaseManagement.Shared.Exceptions;

public class BusinessRuleException : Exception
{
    public string ErrorCode { get; }

    public BusinessRuleException(string message, string errorCode)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}