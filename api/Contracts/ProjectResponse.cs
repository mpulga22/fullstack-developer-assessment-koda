namespace ProjectTracker.Api.Contracts;

/// <summary>
/// A project as returned by the API. <see cref="Status"/> and <see cref="Priority"/>
/// are the display labels ("In Progress", not "InProgress").
/// </summary>
public sealed record ProjectResponse(
    int Id,
    string ClientName,
    string ProjectName,
    string? Description,
    string Status,
    string Priority,
    DateOnly? StartDate,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
