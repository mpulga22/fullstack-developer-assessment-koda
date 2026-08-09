using Microsoft.AspNetCore.Mvc;
using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;
using ProjectTracker.Api.Services;

namespace ProjectTracker.Api.Controllers;

/// <summary>
/// CRUD over client projects. This layer only translates between HTTP and
/// <see cref="IProjectService"/> — no business rules and no data access live here.
/// </summary>
[ApiController]
[Route("projects")]
[Produces("application/json")]
public sealed class ProjectsController(IProjectService projects) : ControllerBase
{
    /// <summary>Lists every project, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProjectResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await projects.GetAllAsync(cancellationToken));
    }

    /// <summary>Gets a single project by id.</summary>
    [HttpGet("{id:int}", Name = nameof(GetById))]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var project = await projects.GetByIdAsync(id, cancellationToken);

        return project is null ? ProjectNotFound(id) : Ok(project);
    }

    /// <summary>Creates a project.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectResponse>> Create(ProjectRequest request, CancellationToken cancellationToken)
    {
        var result = await projects.CreateAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return ValidationFailed(result.Errors);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>Replaces a project. Every field is overwritten with the supplied values.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProjectResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> Update(int id, ProjectRequest request, CancellationToken cancellationToken)
    {
        var result = await projects.UpdateAsync(id, request, cancellationToken);

        return result.Status switch
        {
            ResultStatus.NotFound => ProjectNotFound(id),
            ResultStatus.ValidationFailed => ValidationFailed(result.Errors),
            _ => Ok(result.Value),
        };
    }

    /// <summary>Deletes a project.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        return await projects.DeleteAsync(id, cancellationToken) ? NoContent() : ProjectNotFound(id);
    }

    private ObjectResult ValidationFailed(IReadOnlyDictionary<string, string> errors) =>
        BadRequest(ValidationErrorResponse.Create(errors));

    private ObjectResult ProjectNotFound(int id) =>
        NotFound(new MessageResponse($"Project {id} was not found."));
}
