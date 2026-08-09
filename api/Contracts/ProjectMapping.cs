using ProjectTracker.Api.Common;
using ProjectTracker.Api.Domain;

namespace ProjectTracker.Api.Contracts;

/// <summary>
/// Entity to wire-format translation. Kept out of the entity and the controller so
/// the JSON contract has exactly one definition.
/// </summary>
public static class ProjectMapping
{
    public static ProjectResponse ToResponse(this Project project) => new(
        project.Id,
        project.ClientName,
        project.ProjectName,
        project.Description,
        EnumLabel.For(project.Status),
        EnumLabel.For(project.Priority),
        project.StartDate,
        project.DueDate,
        project.CreatedAt,
        project.UpdatedAt);
}
