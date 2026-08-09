using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ProjectTracker.Api.Contracts;
using Xunit;

namespace ProjectTracker.Api.Tests.Integration;

/// <summary>
/// Covers the HTTP contract: the five routes, their status codes, the Location
/// header, and one single error envelope for every 400.
/// </summary>
public sealed class ProjectsApiTests(ProjectApiFactory factory) : IClassFixture<ProjectApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client = factory.CreateClient();

    private static object ValidPayload(string projectName = "Website redesign") => new
    {
        clientName = "Northwind Trading",
        projectName,
        description = "Rebuild the marketing site.",
        status = "In Progress",
        priority = "High",
        startDate = "2026-08-10",
        dueDate = "2026-08-24",
    };

    private async Task<ProjectResponse> CreateProjectAsync(string projectName = "Website redesign")
    {
        var response = await _client.PostAsJsonAsync("/projects", ValidPayload(projectName));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ProjectResponse>(JsonOptions))!;
    }

    [Fact]
    public async Task Post_WithValidPayload_Returns201WithLocationHeader()
    {
        var response = await _client.PostAsJsonAsync("/projects", ValidPayload("Created project"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<ProjectResponse>(JsonOptions);
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("Northwind Trading", created.ClientName);
        Assert.Equal("In Progress", created.Status);
        Assert.Equal("High", created.Priority);
        Assert.Equal(new DateOnly(2026, 8, 24), created.DueDate);

        // The Location header must actually resolve.
        var followed = await _client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, followed.StatusCode);
    }

    [Fact]
    public async Task Post_WithBlankNames_Returns400WithTheValidationEnvelope()
    {
        var response = await _client.PostAsJsonAsync("/projects", new
        {
            clientName = "   ",
            projectName = (string?)null,
            status = "Planning",
            priority = "Low",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;

        // Exactly "message" and "errors" — never a bare {"error": "Bad Request"}.
        Assert.Equal(new[] { "message", "errors" }, root.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal("Validation failed", root.GetProperty("message").GetString());

        var errors = root.GetProperty("errors");
        Assert.Equal("Client name is required.", errors.GetProperty("clientName").GetString());
        Assert.Equal("Project name is required.", errors.GetProperty("projectName").GetString());
    }

    [Fact]
    public async Task Post_WithUnknownStatus_Returns400ListingTheAllowedValues()
    {
        var response = await _client.PostAsJsonAsync("/projects", new
        {
            clientName = "Northwind Trading",
            projectName = "Website redesign",
            status = "Archived",
            priority = "Low",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.Equal("Validation failed", body!.Message);
        Assert.Equal("Status must be one of: Planning, In Progress, On Hold, Completed.", body.Errors["status"]);
    }

    [Fact]
    public async Task Post_WithUnknownPriority_Returns400ListingTheAllowedValues()
    {
        var response = await _client.PostAsJsonAsync("/projects", new
        {
            clientName = "Northwind Trading",
            projectName = "Website redesign",
            status = "Planning",
            priority = "Urgent",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.Equal("Priority must be one of: Low, Medium, High.", body!.Errors["priority"]);
    }

    [Fact]
    public async Task Post_WithDueDateBeforeStartDate_Returns400()
    {
        var response = await _client.PostAsJsonAsync("/projects", new
        {
            clientName = "Northwind Trading",
            projectName = "Website redesign",
            status = "Planning",
            priority = "Low",
            startDate = "2026-08-24",
            dueDate = "2026-08-10",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.Equal("Due date must be on or after the start date.", body!.Errors["dueDate"]);
    }

    [Fact]
    public async Task Post_WithUnparsableDate_UsesTheSameEnvelopeAndLeaksNoInternals()
    {
        var response = await _client.PostAsJsonAsync("/projects", new
        {
            clientName = "Northwind Trading",
            projectName = "Website redesign",
            status = "Planning",
            priority = "Low",
            dueDate = "not-a-date",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("System.", raw, StringComparison.Ordinal);

        var body = JsonSerializer.Deserialize<ValidationErrorResponse>(raw, JsonOptions);
        Assert.Equal("Validation failed", body!.Message);
        Assert.Equal("The value provided is not valid.", body.Errors["dueDate"]);

        // Only the offending field — not a second, unattachable entry for the body.
        Assert.Equal(new[] { "dueDate" }, body.Errors.Keys.ToArray());
    }

    [Fact]
    public async Task Post_WithMalformedJson_Returns400WithTheSameEnvelope()
    {
        var response = await _client.PostAsync(
            "/projects",
            new StringContent("{ not json", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.Equal("Validation failed", body!.Message);
        Assert.NotEmpty(body.Errors);
    }

    [Fact]
    public async Task Get_ReturnsTheCreatedProject()
    {
        var created = await CreateProjectAsync("Readable project");

        var fetched = await _client.GetFromJsonAsync<ProjectResponse>($"/projects/{created.Id}", JsonOptions);

        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal("Readable project", fetched.ProjectName);
    }

    [Fact]
    public async Task Get_WithUnknownId_Returns404()
    {
        var response = await _client.GetAsync("/projects/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<MessageResponse>(JsonOptions);
        Assert.Equal("Project 999999 was not found.", body!.Message);
    }

    [Fact]
    public async Task GetAll_IncludesCreatedProjects()
    {
        var created = await CreateProjectAsync("Listed project");

        var all = await _client.GetFromJsonAsync<List<ProjectResponse>>("/projects", JsonOptions);

        Assert.Contains(all!, project => project.Id == created.Id);
    }

    [Fact]
    public async Task Put_ReplacesTheProject()
    {
        var created = await CreateProjectAsync("Before update");

        var response = await _client.PutAsJsonAsync($"/projects/{created.Id}", new
        {
            clientName = "Fabrikam Logistics",
            projectName = "After update",
            status = "Completed",
            priority = "Low",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<ProjectResponse>(JsonOptions);
        Assert.Equal(created.Id, updated!.Id);
        Assert.Equal("After update", updated.ProjectName);
        Assert.Equal("Completed", updated.Status);
        Assert.Null(updated.DueDate);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
    }

    [Fact]
    public async Task Put_WithUnknownId_Returns404()
    {
        var response = await _client.PutAsJsonAsync("/projects/999999", ValidPayload());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_WithInvalidPayload_Returns400()
    {
        var created = await CreateProjectAsync("Invalid update");

        var response = await _client.PutAsJsonAsync($"/projects/{created.Id}", new
        {
            clientName = "Northwind Trading",
            projectName = "  ",
            status = "Planning",
            priority = "Low",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ValidationErrorResponse>(JsonOptions);
        Assert.Equal("Project name is required.", body!.Errors["projectName"]);
    }

    [Fact]
    public async Task Delete_Returns204AndTheProjectIsGone()
    {
        var created = await CreateProjectAsync("Doomed project");

        var deleted = await _client.DeleteAsync($"/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var fetched = await _client.GetAsync($"/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);
    }

    [Fact]
    public async Task Delete_WithUnknownId_Returns404()
    {
        var response = await _client.DeleteAsync("/projects/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
