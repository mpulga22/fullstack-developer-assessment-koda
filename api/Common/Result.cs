namespace ProjectTracker.Api.Common;

public enum ResultStatus
{
    Success,
    ValidationFailed,
    NotFound,
}

/// <summary>
/// Outcome of a service call: a value, a set of field errors, or "no such record".
/// </summary>
/// <remarks>
/// Services return this instead of throwing, so the three outcomes the API cares
/// about (200/201, 400, 404) are part of the method signature rather than
/// something a caller has to know to catch.
/// </remarks>
public sealed class Result<T>
{
    private static readonly IReadOnlyDictionary<string, string> NoErrors =
        new Dictionary<string, string>();

    private Result(ResultStatus status, T? value, IReadOnlyDictionary<string, string> errors)
    {
        Status = status;
        Value = value;
        Errors = errors;
    }

    public ResultStatus Status { get; }

    public T? Value { get; }

    /// <summary>Field name to message. Empty unless <see cref="Status"/> is <see cref="ResultStatus.ValidationFailed"/>.</summary>
    public IReadOnlyDictionary<string, string> Errors { get; }

    public bool IsSuccess => Status == ResultStatus.Success;

    public static Result<T> Success(T value) => new(ResultStatus.Success, value, NoErrors);

    public static Result<T> ValidationFailed(IReadOnlyDictionary<string, string> errors) =>
        new(ResultStatus.ValidationFailed, default, errors);

    public static Result<T> NotFound() => new(ResultStatus.NotFound, default, NoErrors);
}
