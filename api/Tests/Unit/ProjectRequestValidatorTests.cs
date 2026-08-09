using ProjectTracker.Api.Common;
using ProjectTracker.Api.Contracts;
using ProjectTracker.Api.Domain;
using ProjectTracker.Api.Services.Validation;
using Xunit;

namespace ProjectTracker.Api.Tests.Unit;

public class ProjectRequestValidatorTests
{
    private static ProjectRequest ValidRequest(Action<ProjectRequestBuilder>? customise = null)
    {
        var builder = new ProjectRequestBuilder();
        customise?.Invoke(builder);
        return builder.Build();
    }

    [Fact]
    public void Validate_WithCompleteRequest_Succeeds()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest());

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Errors);
        Assert.Equal(ProjectStatus.InProgress, result.Value!.Status);
        Assert.Equal(ProjectPriority.High, result.Value.Priority);
    }

    [Fact]
    public void Validate_TrimsNamesAndDescription()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
        {
            request.ClientName = "  Northwind Trading  ";
            request.ProjectName = "  Website redesign  ";
            request.Description = "  Rebuild the site.  ";
        }));

        Assert.True(result.IsSuccess);
        Assert.Equal("Northwind Trading", result.Value!.ClientName);
        Assert.Equal("Website redesign", result.Value.ProjectName);
        Assert.Equal("Rebuild the site.", result.Value.Description);
    }

    // Rule 1: clientName is required; empty and whitespace-only are invalid.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Validate_WithBlankClientName_ReportsFieldError(string? clientName)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.ClientName = clientName));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal("Client name is required.", result.Errors["clientName"]);
    }

    // Rule 2: projectName is required; empty and whitespace-only are invalid.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Validate_WithBlankProjectName_ReportsFieldError(string? projectName)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.ProjectName = projectName));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal("Project name is required.", result.Errors["projectName"]);
    }

    [Fact]
    public void Validate_WithOverlongClientName_ReportsFieldError()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
            request.ClientName = new string('a', ProjectRules.NameMaxLength + 1)));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Contains("200 characters or fewer", result.Errors["clientName"]);
    }

    [Fact]
    public void Validate_AtMaximumNameLength_Succeeds()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
            request.ClientName = new string('a', ProjectRules.NameMaxLength)));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_WithOverlongDescription_ReportsFieldError()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
            request.Description = new string('a', ProjectRules.DescriptionMaxLength + 1)));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Contains("2000 characters or fewer", result.Errors["description"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithBlankDescription_StoresNull(string? description)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Description = description));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value!.Description);
    }

    // Rule 3: status must be one of the four permitted values.
    [Theory]
    [InlineData("Planning", ProjectStatus.Planning)]
    [InlineData("In Progress", ProjectStatus.InProgress)]
    [InlineData("On Hold", ProjectStatus.OnHold)]
    [InlineData("Completed", ProjectStatus.Completed)]
    [InlineData("in progress", ProjectStatus.InProgress)]
    [InlineData("  On Hold  ", ProjectStatus.OnHold)]
    public void Validate_AcceptsEveryStatusLabel(string status, ProjectStatus expected)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Status = status));

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value!.Status);
    }

    // Rule 4: priority must be one of the three permitted values.
    [Theory]
    [InlineData("Low", ProjectPriority.Low)]
    [InlineData("Medium", ProjectPriority.Medium)]
    [InlineData("High", ProjectPriority.High)]
    public void Validate_AcceptsEveryPriorityLabel(string priority, ProjectPriority expected)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Priority = priority));

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value!.Priority);
    }

    [Theory]
    [InlineData("Archived")]
    [InlineData("InProgress")]
    [InlineData("Done")]
    public void Validate_WithUnknownStatus_ReportsAllowedValues(string status)
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Status = status));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal("Status must be one of: Planning, In Progress, On Hold, Completed.", result.Errors["status"]);
    }

    [Fact]
    public void Validate_WithUnknownPriority_ReportsAllowedValues()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Priority = "Urgent"));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal("Priority must be one of: Low, Medium, High.", result.Errors["priority"]);
    }

    [Fact]
    public void Validate_WithMissingStatus_ReportsFieldError()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Status = null));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Contains("Status is required", result.Errors["status"]);
    }

    [Fact]
    public void Validate_WithMissingPriority_ReportsFieldError()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request => request.Priority = null));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Contains("Priority is required", result.Errors["priority"]);
    }

    // Rule 5: when both dates are supplied, dueDate >= startDate.
    [Fact]
    public void Validate_WithDueDateBeforeStartDate_ReportsFieldError()
    {
        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
        {
            request.StartDate = new DateOnly(2026, 8, 10);
            request.DueDate = new DateOnly(2026, 8, 9);
        }));

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal("Due date must be on or after the start date.", result.Errors["dueDate"]);
    }

    [Fact]
    public void Validate_WithDueDateEqualToStartDate_Succeeds()
    {
        var sameDay = new DateOnly(2026, 8, 10);

        var result = ProjectRequestValidator.Validate(ValidRequest(request =>
        {
            request.StartDate = sameDay;
            request.DueDate = sameDay;
        }));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_WithOnlyOneDate_Succeeds()
    {
        var startOnly = ProjectRequestValidator.Validate(ValidRequest(request =>
        {
            request.StartDate = new DateOnly(2026, 8, 10);
            request.DueDate = null;
        }));

        var dueOnly = ProjectRequestValidator.Validate(ValidRequest(request =>
        {
            request.StartDate = null;
            request.DueDate = new DateOnly(2026, 1, 1);
        }));

        Assert.True(startOnly.IsSuccess);
        Assert.True(dueOnly.IsSuccess);
    }

    /// <summary>All failures are returned for a request, not just the first one.</summary>
    [Fact]
    public void Validate_ReportsEveryProblemInOnePass()
    {
        var result = ProjectRequestValidator.Validate(new ProjectRequest
        {
            ClientName = "  ",
            ProjectName = null,
            Status = "Archived",
            Priority = "Urgent",
            StartDate = new DateOnly(2026, 8, 10),
            DueDate = new DateOnly(2026, 8, 1),
        });

        Assert.Equal(ResultStatus.ValidationFailed, result.Status);
        Assert.Equal(
            new[] { "clientName", "dueDate", "priority", "projectName", "status" },
            result.Errors.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray());
    }

    /// <summary>Mutable builder so each test states only the field it cares about.</summary>
    private sealed class ProjectRequestBuilder
    {
        public string? ClientName { get; set; } = "Northwind Trading";
        public string? ProjectName { get; set; } = "Website redesign";
        public string? Description { get; set; } = "Rebuild the marketing site.";
        public string? Status { get; set; } = "In Progress";
        public string? Priority { get; set; } = "High";
        public DateOnly? StartDate { get; set; } = new DateOnly(2026, 8, 10);
        public DateOnly? DueDate { get; set; } = new DateOnly(2026, 8, 24);

        public ProjectRequest Build() => new()
        {
            ClientName = ClientName,
            ProjectName = ProjectName,
            Description = Description,
            Status = Status,
            Priority = Priority,
            StartDate = StartDate,
            DueDate = DueDate,
        };
    }
}
