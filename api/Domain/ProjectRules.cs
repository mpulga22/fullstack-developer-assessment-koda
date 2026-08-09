namespace ProjectTracker.Api.Domain;

/// <summary>
/// Field limits shared by request validation and the EF Core model, so the two
/// cannot drift apart.
/// </summary>
public static class ProjectRules
{
    public const int NameMaxLength = 200;

    public const int DescriptionMaxLength = 2000;
}
