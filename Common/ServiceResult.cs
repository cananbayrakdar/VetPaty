namespace VetPaty.Common;

public enum ServiceErrorType
{
    Validation,
    NotFound,
    Conflict
}

// Veri döndürmeyen işlemler için (ör. silme, iptal).
public class ServiceResult
{
    public ServiceErrorType? ErrorType { get; }
    public string? ErrorMessage { get; }
    public bool Succeeded => ErrorType is null;

    protected ServiceResult(ServiceErrorType? errorType = null, string? errorMessage = null)
    {
        ErrorType = errorType;
        ErrorMessage = errorMessage;
    }

    public static ServiceResult Success() => new();

    public static ServiceResult Fail(ServiceErrorType errorType, string errorMessage)
        => new(errorType, errorMessage);
}

// Veri döndüren işlemler için (ör. oluşturulan randevu).
public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; }

    private ServiceResult(T value) => Value = value;

    private ServiceResult(ServiceErrorType errorType, string errorMessage)
        : base(errorType, errorMessage) { }

    public static ServiceResult<T> Success(T value) => new(value);

    public new static ServiceResult<T> Fail(ServiceErrorType errorType, string errorMessage)
        => new(errorType, errorMessage);
}
