namespace ProjectTracker.Api.Contracts;

/// <summary>
/// The single shape every 400 uses:
/// <c>{ "message": "Validation failed", "errors": { "&lt;field&gt;": "&lt;message&gt;" } }</c>.
/// </summary>
public sealed record ValidationErrorResponse(string Message, IReadOnlyDictionary<string, string> Errors)
{
    public const string ValidationFailedMessage = "Validation failed";

    public static ValidationErrorResponse Create(IReadOnlyDictionary<string, string> errors) =>
        new(ValidationFailedMessage, errors);
}
