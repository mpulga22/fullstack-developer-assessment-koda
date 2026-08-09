using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;
using ProjectTracker.Api.Domain;

namespace ProjectTracker.Api.Services.Validation;

/// <summary>
/// Server-side validation for project payloads. This is the authoritative check —
/// the React form's own checks are a UX convenience and never the only gate.
/// </summary>
/// <remarks>
/// A static class because validating a request is a pure function: no state, no
/// dependencies, nothing worth mocking. Tests call it directly.
/// <para>
/// It reports every problem it finds in one pass rather than stopping at the first,
/// so a form can highlight all the offending fields at once.
/// </para>
/// </remarks>
public static class ProjectRequestValidator
{
    public static Result<ValidatedProject> Validate(ProjectRequest request)
    {
        var errors = new Dictionary<string, string>();

        var clientName = ValidateName(request.ClientName, "clientName", "Client name", errors);
        var projectName = ValidateName(request.ProjectName, "projectName", "Project name", errors);
        var description = ValidateDescription(request.Description, errors);
        var status = ValidateEnum<ProjectStatus>(request.Status, "status", "Status", errors);
        var priority = ValidateEnum<ProjectPriority>(request.Priority, "priority", "Priority", errors);
        ValidateDateOrder(request, errors);

        if (errors.Count > 0)
        {
            return Result<ValidatedProject>.ValidationFailed(errors);
        }

        return Result<ValidatedProject>.Success(new ValidatedProject(
            clientName!,
            projectName!,
            description,
            status!.Value,
            priority!.Value,
            request.StartDate,
            request.DueDate));
    }

    /// <summary>Required, non-blank, length-capped. Returns the trimmed value.</summary>
    private static string? ValidateName(string? value, string field, string label, Dictionary<string, string> errors)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            errors[field] = $"{label} is required.";
            return null;
        }

        if (trimmed.Length > ProjectRules.NameMaxLength)
        {
            errors[field] = $"{label} must be {ProjectRules.NameMaxLength} characters or fewer.";
            return null;
        }

        return trimmed;
    }

    /// <summary>Optional. A whitespace-only description is stored as null, not as blanks.</summary>
    private static string? ValidateDescription(string? value, Dictionary<string, string> errors)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > ProjectRules.DescriptionMaxLength)
        {
            errors["description"] = $"Description must be {ProjectRules.DescriptionMaxLength} characters or fewer.";
            return null;
        }

        return trimmed;
    }

    private static TEnum? ValidateEnum<TEnum>(string? value, string field, string label, Dictionary<string, string> errors)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = $"{label} is required. Allowed values: {EnumLabel.AllAsText<TEnum>()}.";
            return null;
        }

        if (!EnumLabel.TryParse<TEnum>(value, out var parsed))
        {
            errors[field] = $"{label} must be one of: {EnumLabel.AllAsText<TEnum>()}.";
            return null;
        }

        return parsed;
    }

    /// <summary>Both dates are optional, but a due date may not precede a start date.</summary>
    private static void ValidateDateOrder(ProjectRequest request, Dictionary<string, string> errors)
    {
        if (request.StartDate is { } start && request.DueDate is { } due && due < start)
        {
            errors["dueDate"] = "Due date must be on or after the start date.";
        }
    }
}
