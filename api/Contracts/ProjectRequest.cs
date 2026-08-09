namespace ProjectTracker.Api.Contracts;

/// <summary>
/// Payload for creating and updating a project.
/// </summary>
/// <remarks>
/// One type serves both verbs because <c>PUT</c> applies the same validation rules as
/// <c>POST</c> and is a full replacement, so it carries exactly the same fields.
/// Splitting it into two identical records would be duplication without a rule to
/// justify it.
/// <para>
/// Every property is nullable on purpose: "missing" is a validation concern, not a
/// model-binding one. Taking <see cref="Status"/> and <see cref="Priority"/> as
/// strings lets the validator report an unknown value as a field error instead of
/// letting the JSON deserialiser reject the whole body.
/// </para>
/// </remarks>
public sealed record ProjectRequest
{
    /// <example>Northwind Trading</example>
    public string? ClientName { get; init; }

    /// <example>Website redesign</example>
    public string? ProjectName { get; init; }

    public string? Description { get; init; }

    /// <example>In Progress</example>
    public string? Status { get; init; }

    /// <example>High</example>
    public string? Priority { get; init; }

    /// <example>2026-08-10</example>
    public DateOnly? StartDate { get; init; }

    /// <example>2026-08-24</example>
    public DateOnly? DueDate { get; init; }
}
