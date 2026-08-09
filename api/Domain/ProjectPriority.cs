using System.Runtime.Serialization;

namespace ProjectTracker.Api.Domain;

/// <summary>
/// Relative importance of a project. The set of values is fixed by the domain rules
/// and must not be extended.
/// </summary>
public enum ProjectPriority
{
    [EnumMember(Value = "Low")]
    Low = 0,

    [EnumMember(Value = "Medium")]
    Medium = 1,

    [EnumMember(Value = "High")]
    High = 2,
}
