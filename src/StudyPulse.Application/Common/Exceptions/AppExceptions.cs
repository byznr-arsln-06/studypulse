namespace StudyPulse.Application.Common.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }

    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, 404) { }
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message, 403) { }
}

public sealed class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message) : base(message, 401) { }
}

public sealed class ValidationAppException : AppException
{
    public ValidationAppException(string message) : base(message, 400) { }
}

public sealed class ConflictAppException : AppException
{
    public ConflictAppException(string message) : base(message, 409) { }
}

public sealed class QuotaExceededException : AppException
{
    public QuotaExceededException(string message) : base(message, 402) { }
}
