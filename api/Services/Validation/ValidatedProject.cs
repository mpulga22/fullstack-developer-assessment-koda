using ProjectTracker.Api.Domain;

namespace ProjectTracker.Api.Services.Validation;

/// <summary>
/// A request that has passed validation: names trimmed and known non-blank, enums
/// parsed, date order checked.
/// </summary>
/// <remarks>
/// Parsing into this type rather than re-reading the raw request means the service
/// cannot accidentally persist an unvalidated value — the compiler will not give it
/// one.
/// </remarks>
public sealed record ValidatedProject(
    string ClientName,
    string ProjectName,
    string? Description,
    ProjectStatus Status,
    ProjectPriority Priority,
    DateOnly? StartDate,
    DateOnly? DueDate);
