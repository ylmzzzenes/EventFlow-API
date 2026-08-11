namespace EventFlow.API.Services;

public class ServiceResult
{
    public bool Succeeded { get; private set; }

    public string? ErrorType { get; private set; }

    public string? Message { get; private set; }

    public object? Data { get; private set; }

    public static ServiceResult Success(object? data = null)
    {
        return new ServiceResult
        {
            Succeeded = true,
            Data = data
        };
    }

    public static ServiceResult Fail(string errorType, string message)
    {
        return new ServiceResult
        {
            Succeeded = false,
            ErrorType = errorType,
            Message = message
        };
    }
}
