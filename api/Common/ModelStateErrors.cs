using Microsoft.AspNetCore.Mvc.ModelBinding;
using ProjectTracker.Api.Contracts;

namespace ProjectTracker.Api.Common;

/// <summary>
/// Converts model-binding failures into the project's validation envelope.
/// </summary>
/// <remarks>
/// Without this, a malformed body (<c>"dueDate": "not-a-date"</c>) would return
/// ASP.NET's default <c>ProblemDetails</c> — a different shape from every other 400
/// the API produces, which is exactly what the API conventions forbid.
/// <para>
/// The framework's own message is discarded: it leaks CLR type names such as
/// <c>System.Nullable`1[System.DateOnly]</c> to the client. Business rules never
/// reach here — they are handled by <c>TaskRequestValidator</c>, which produces
/// specific messages.
/// </para>
/// </remarks>
public static class ModelStateErrors
{
    private const string InvalidValueMessage = "The value provided is not valid.";

    private const string FallbackFieldName = "request";

    public static ValidationErrorResponse ToResponse(ModelStateDictionary modelState)
    {
        var failedKeys = new List<string>();
        foreach (var entry in modelState)
        {
            if (entry.Value.Errors.Count > 0)
            {
                failedKeys.Add(entry.Key);
            }
        }

        // A bad value inside the body is reported twice: once against the offending
        // JSON path ("$.dueDate") and once against the action parameter as a whole.
        // Only the specific one is worth returning — the parameter-level entry would
        // show up in a form as an error with no field to attach it to.
        var specificKeys = failedKeys
            .Where(key => key.StartsWith("$.", StringComparison.Ordinal))
            .ToList();

        var errors = new Dictionary<string, string>();

        foreach (var key in specificKeys.Count > 0 ? specificKeys : failedKeys)
        {
            errors[ToFieldName(key)] = InvalidValueMessage;
        }

        if (errors.Count == 0)
        {
            errors[FallbackFieldName] = InvalidValueMessage;
        }

        return ValidationErrorResponse.Create(errors);
    }

    /// <summary>
    /// Model state keys for JSON bodies arrive as JSON paths (<c>$.dueDate</c>); the
    /// whole-body failure arrives as <c>$</c> or an empty key.
    /// </summary>
    private static string ToFieldName(string key)
    {
        var name = key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;

        return name is "" or "$" ? FallbackFieldName : name;
    }
}
