using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectTracker.Api.Data.Conversions;
using ProjectTracker.Api.Domain;

namespace ProjectTracker.Api.Data.Configurations;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(project => project.Id);

        builder.Property(project => project.ClientName)
            .IsRequired()
            .HasMaxLength(ProjectRules.NameMaxLength);

        builder.Property(project => project.ProjectName)
            .IsRequired()
            .HasMaxLength(ProjectRules.NameMaxLength);

        builder.Property(project => project.Description)
            .HasMaxLength(ProjectRules.DescriptionMaxLength);

        // Stored as text so the database is readable on its own and stays correct if
        // the enum members are ever reordered.
        builder.Property(project => project.Status)
            .IsRequired()
            .HasMaxLength(32)
            .HasConversion<string>();

        builder.Property(project => project.Priority)
            .IsRequired()
            .HasMaxLength(32)
            .HasConversion<string>();

        // See UtcTicksConverter: SQLite cannot sort EF's default DateTimeOffset
        // mapping, and the newest-first project list depends on sorting.
        builder.Property(project => project.CreatedAt).HasConversion<UtcTicksConverter>();
        builder.Property(project => project.UpdatedAt).HasConversion<UtcTicksConverter>();

        builder.HasIndex(project => project.Status);
        builder.HasIndex(project => project.DueDate);
        builder.HasIndex(project => project.CreatedAt);
    }
}
