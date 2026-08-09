using Microsoft.EntityFrameworkCore;
using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;
using ProjectTracker.Api.Data;
using ProjectTracker.Api.Domain;
using ProjectTracker.Api.Services;
using ProjectTracker.Api.Tests.Support;
using Xunit;

namespace ProjectTracker.Api.Tests.Unit;

public sealed class ProjectServiceTests : IDisposable
{
    private static readonly DateTimeOffset CreatedInstant = new(2026, 8, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private readonly FixedTimeProvider _clock = new(CreatedInstant);
    private readonly AppDbContext _db;
    private readonly ProjectService _service;

    public ProjectServiceTests()
    {
        _db = _database.CreateContext();
        _service = new ProjectService(_db, _clock);
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }

    /// <summary>A second context, so assertions read the database rather than the change tracker.</summary>
    private AppDbContext Verification() => _database.CreateContext();

    private static ProjectRequest NewRequest(
        string? clientName = "Northwind Trading",
        string? projectName = "Website redesign",
        string status = "Planning",
        string priority = "Medium") => new()
        {
            ClientName = clientName,
            ProjectName = projectName,
            Description = "Rebuild the marketing site.",
            Status = status,
            Priority = priority,
            StartDate = new DateOnly(2026, 8, 10),
            DueDate = new DateOnly(2026, 8, 24),
        };

    [Fact]
    public async Task CreateAsync_PersistsTheProjectAndReturnsDisplayLabels()
    {
        var result = await _service.CreateAsync(NewRequest(status: "In Progress", priority: "High"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("In Progress", result.Value!.Status);
        Assert.Equal("High", result.Value.Priority);
        Assert.Equal(CreatedInstant, result.Value.CreatedAt);
        Assert.Equal(CreatedInstant, result.Value.UpdatedAt);

        await using var db = Verification();
        var stored = await db.Projects.SingleAsync();
        Assert.Equal(result.Value.Id, stored.Id);
        Assert.Equal(ProjectStatus.InProgress, stored.Status);
        Assert.Equal(ProjectPriority.High, stored.Priority);
        Assert.Equal(new DateOnly(2026, 8, 24), stored.DueDate);
    }

    /// <summary>Data must survive a restart, so it has to reach the database, not just the response.</summary>
    [Fact]
    public async Task CreateAsync_PersistsAcrossANewContext()
    {
        var created = await _service.CreateAsync(NewRequest(), default);

        await using var db = Verification();
        var reloaded = new ProjectService(db, _clock);

        var found = await reloaded.GetByIdAsync(created.Value!.Id, default);
        Assert.NotNull(found);
        Assert.Equal("Website redesign", found.ProjectName);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidRequest_PersistsNothing()
    {
        var result = await _service.CreateAsync(NewRequest(clientName: "   "), default);

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.True(result.Errors.ContainsKey("clientName"));

        await using var db = Verification();
        Assert.False(await db.Projects.AnyAsync());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsNewestFirst()
    {
        await _service.CreateAsync(NewRequest(projectName: "First"), default);
        _clock.Now = CreatedInstant.AddMinutes(5);
        await _service.CreateAsync(NewRequest(projectName: "Second"), default);

        var all = await _service.GetAllAsync(default);

        Assert.Equal(new[] { "Second", "First" }, all.Select(project => project.ProjectName).ToArray());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsTheProject()
    {
        var created = await _service.CreateAsync(NewRequest(), default);

        var found = await _service.GetByIdAsync(created.Value!.Id, default);

        Assert.NotNull(found);
        Assert.Equal("Website redesign", found.ProjectName);
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNull()
    {
        Assert.Null(await _service.GetByIdAsync(404, default));
    }

    [Fact]
    public async Task UpdateAsync_ReplacesEveryFieldAndTouchesUpdatedAt()
    {
        var created = await _service.CreateAsync(NewRequest(), default);

        var updatedInstant = CreatedInstant.AddHours(3);
        _clock.Now = updatedInstant;

        var result = await _service.UpdateAsync(created.Value!.Id, new ProjectRequest
        {
            ClientName = "Fabrikam Logistics",
            ProjectName = "Driver mobile app",
            Description = null,
            Status = "Completed",
            Priority = "Low",
            StartDate = null,
            DueDate = null,
        }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal("Fabrikam Logistics", result.Value!.ClientName);
        Assert.Equal("Driver mobile app", result.Value.ProjectName);
        Assert.Equal("Completed", result.Value.Status);
        Assert.Equal("Low", result.Value.Priority);
        Assert.Null(result.Value.Description);
        Assert.Null(result.Value.StartDate);
        Assert.Null(result.Value.DueDate);
        Assert.Equal(CreatedInstant, result.Value.CreatedAt);
        Assert.Equal(updatedInstant, result.Value.UpdatedAt);
    }

    [Fact]
    public async Task UpdateAsync_WithUnknownId_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(404, NewRequest(), default);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    /// <summary>PUT applies the same rules as POST.</summary>
    [Fact]
    public async Task UpdateAsync_WithInvalidRequest_LeavesTheStoredProjectUntouched()
    {
        var created = await _service.CreateAsync(NewRequest(), default);

        var result = await _service.UpdateAsync(created.Value!.Id, NewRequest(projectName: "  "), default);

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);

        await using var db = Verification();
        var stored = await db.Projects.SingleAsync();
        Assert.Equal("Website redesign", stored.ProjectName);
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheProject()
    {
        var created = await _service.CreateAsync(NewRequest(), default);

        Assert.True(await _service.DeleteAsync(created.Value!.Id, default));

        await using var db = Verification();
        Assert.False(await db.Projects.AnyAsync());
    }

    [Fact]
    public async Task DeleteAsync_WithUnknownId_ReturnsFalse()
    {
        Assert.False(await _service.DeleteAsync(404, default));
    }
}
