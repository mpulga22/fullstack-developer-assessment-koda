namespace ProjectTracker.Api.Domain;

/// <summary>
/// A piece of client work tracked by the agency.
/// </summary>
public class Project
{
    public int Id { get; set; }

    /// <summary>Client the work belongs to. Required, non-blank.</summary>
    public string ClientName { get; set; } = string.Empty;

    /// <summary>Name of the project. Required, non-blank.</summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>Free-text detail. Optional.</summary>
    public string? Description { get; set; }

    public ProjectStatus Status { get; set; }

    public ProjectPriority Priority { get; set; }

    /// <summary>Date the work starts. Optional.</summary>
    public DateOnly? StartDate { get; set; }

    /// <summary>Date the work is due. Must not precede <see cref="StartDate"/>.</summary>
    public DateOnly? DueDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
