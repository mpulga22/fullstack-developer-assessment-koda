using System.Runtime.Serialization;

namespace ProjectTracker.Api.Domain;

/// <summary>
/// Lifecycle stage of a project. The set of values is fixed by the domain rules and
/// must not be extended.
/// </summary>
/// <remarks>
/// The <see cref="EnumMemberAttribute"/> values are the wire format — "In Progress"
/// is not expressible as a C# identifier, so the label lives here rather than being
/// spelled out as a string literal wherever it is needed.
/// </remarks>
public enum ProjectStatus
{
    [EnumMember(Value = "Planning")]
    Planning = 0,

    [EnumMember(Value = "In Progress")]
    InProgress = 1,

    [EnumMember(Value = "On Hold")]
    OnHold = 2,

    [EnumMember(Value = "Completed")]
    Completed = 3,
}
