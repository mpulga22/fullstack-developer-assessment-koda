using Microsoft.EntityFrameworkCore;
using ProjectTracker.Api.Domain;

namespace ProjectTracker.Api.Data;

/// <summary>
/// Puts a handful of example projects in an empty development database so the UI has
/// something to show on a fresh clone. Never runs outside Development.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, TimeProvider clock, CancellationToken cancellationToken = default)
    {
        if (await db.Projects.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);

        db.Projects.AddRange(
            new Project
            {
                ClientName = "Northwind Trading",
                ProjectName = "Website redesign",
                Description = "Rebuild the public marketing site on the new design system.",
                Status = ProjectStatus.InProgress,
                Priority = ProjectPriority.High,
                StartDate = today.AddDays(-7),
                DueDate = today.AddDays(14),
                CreatedAt = now,
                UpdatedAt = now,
            },
            new Project
            {
                ClientName = "Northwind Trading",
                ProjectName = "SEO audit",
                Description = null,
                Status = ProjectStatus.Planning,
                Priority = ProjectPriority.Medium,
                StartDate = today.AddDays(3),
                DueDate = null,
                CreatedAt = now,
                UpdatedAt = now,
            },
            new Project
            {
                ClientName = "Fabrikam Logistics",
                ProjectName = "Driver mobile app",
                Description = "Blocked on the client's API credentials.",
                Status = ProjectStatus.OnHold,
                Priority = ProjectPriority.Low,
                StartDate = today.AddDays(-21),
                DueDate = today.AddDays(-2),
                CreatedAt = now,
                UpdatedAt = now,
            },
            new Project
            {
                ClientName = "Contoso Health",
                ProjectName = "Patient portal accessibility review",
                Description = "WCAG 2.2 AA pass across the booking flow.",
                Status = ProjectStatus.Completed,
                Priority = ProjectPriority.Medium,
                StartDate = today.AddDays(-40),
                DueDate = today.AddDays(-10),
                CreatedAt = now,
                UpdatedAt = now,
            });

        await db.SaveChangesAsync(cancellationToken);
    }
}
