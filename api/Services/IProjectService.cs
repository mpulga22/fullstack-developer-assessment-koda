using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;

namespace ProjectTracker.Api.Services;

/// <summary>
/// Project use cases. Controllers translate these outcomes into HTTP; nothing above
/// this interface touches EF Core, and no business rule lives above it.
/// </summary>
public interface IProjectService
{
    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(CancellationToken cancellationToken);

    /// <returns>The project, or <c>null</c> if no project has that id.</returns>
    Task<ProjectResponse?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<Result<ProjectResponse>> CreateAsync(ProjectRequest request, CancellationToken cancellationToken);

    Task<Result<ProjectResponse>> UpdateAsync(int id, ProjectRequest request, CancellationToken cancellationToken);

    /// <returns><c>true</c> if a project was deleted, <c>false</c> if no project had that id.</returns>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
