namespace SiteDocs.Application.Common;

public enum ErrorKind { Validation, NotFound, Conflict }

public sealed record AppError(ErrorKind Kind, string Message, string? Field = null)
{
    public static AppError Validation(string message, string? field = null) => new(ErrorKind.Validation, message, field);
    public static AppError NotFound(string message) => new(ErrorKind.NotFound, message);
    public static AppError Conflict(string message) => new(ErrorKind.Conflict, message);
}

/// <summary>
/// Expected failures are values, not exceptions. Exceptions stay for the unexpected
/// (database down, disk full). The API maps Error.Kind to an HTTP status in one place.
/// </summary>
public readonly record struct Result<T>
{
    private Result(T? value, AppError? error) { Value = value; Error = error; }

    public T? Value { get; }
    public AppError? Error { get; }
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value, null);
    public static implicit operator Result<T>(AppError error) => new(default, error);
}

/// <summary>Success with no payload.</summary>
public readonly record struct Unit
{
    public static Unit Value => default;
}
