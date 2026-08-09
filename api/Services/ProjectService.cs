using Microsoft.EntityFrameworkCore;
using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;
using ProjectTracker.Api.Data;
using ProjectTracker.Api.Domain;
using ProjectTracker.Api.Services.Validation;

namespace ProjectTracker.Api.Services;

/// <inheritdoc cref="IProjectService"/>
/// <remarks>
/// <paramref name="clock"/> is injected rather than calling <c>DateTimeOffset.UtcNow</c>
/// so timestamps are assertable in tests.
/// </remarks>
public sealed class ProjectService(AppDbContext db, TimeProvider clock) : IProjectService
{
    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var projects = await db.Projects
            .AsNoTracking()
            .OrderByDescending(project => project.CreatedAt)
            .ThenByDescending(project => project.Id)
            .ToListAsync(cancellationToken);

        return projects.Select(project => project.ToResponse()).ToList();
    }

    public async Task<ProjectResponse?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var project = await db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(project => project.Id == id, cancellationToken);

        return project?.ToResponse();
    }

    public async Task<Result<ProjectResponse>> CreateAsync(ProjectRequest request, CancellationToken cancellationToken)
    {
        var validation = ProjectRequestValidator.Validate(request);
        if (!validation.IsSuccess)
        {
            return Result<ProjectResponse>.ValidationFailed(validation.Errors);
        }

        var now = clock.GetUtcNow();
        var project = new Project { CreatedAt = now, UpdatedAt = now };
        Apply(validation.Value!, project);

        db.Projects.Add(project);
        await db.SaveChangesAsync(cancellationToken);

        return Result<ProjectResponse>.Success(project.ToResponse());
    }

    public async Task<Result<ProjectResponse>> UpdateAsync(int id, ProjectRequest request, CancellationToken cancellationToken)
    {
        // Existence is checked first: a request against a project that does not exist
        // is a 404 regardless of what the body contains.
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Result<ProjectResponse>.NotFound();
        }

        var validation = ProjectRequestValidator.Validate(request);
        if (!validation.IsSuccess)
        {
            return Result<ProjectResponse>.ValidationFailed(validation.Errors);
        }

        Apply(validation.Value!, project);
        project.UpdatedAt = clock.GetUtcNow();

        await db.SaveChangesAsync(cancellationToken);

        return Result<ProjectResponse>.Success(project.ToResponse());
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return false;
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>Copies a validated payload onto an entity. PUT is a full replacement.</summary>
    private static void Apply(ValidatedProject source, Project target)
    {
        target.ClientName = source.ClientName;
        target.ProjectName = source.ProjectName;
        target.Description = source.Description;
        target.Status = source.Status;
        target.Priority = source.Priority;
        target.StartDate = source.StartDate;
        target.DueDate = source.DueDate;
    }
}
