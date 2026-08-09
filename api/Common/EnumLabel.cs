using System.Reflection;
using System.Runtime.Serialization;

namespace ProjectTracker.Api.Common;

/// <summary>
/// Translates between enum members and the display labels used on the wire
/// (<c>InProgress</c> &lt;-&gt; <c>"In Progress"</c>).
/// </summary>
/// <remarks>
/// Labels come from <see cref="EnumMemberAttribute"/> on the enum member, falling
/// back to the member name. Keeping the mapping here means the JSON contract, the
/// validation messages, and the Swagger docs all read from one source.
/// </remarks>
public static class EnumLabel
{
    /// <summary>Label for a single value.</summary>
    public static string For<TEnum>(TEnum value) where TEnum : struct, Enum =>
        Cache<TEnum>.ByValue.TryGetValue(value, out var label) ? label : value.ToString();

    /// <summary>
    /// All labels in declaration order as a comma-separated list, e.g.
    /// <c>Planning, In Progress, On Hold, Completed</c> — used to build error messages
    /// that tell the caller what to fix.
    /// </summary>
    public static string AllAsText<TEnum>() where TEnum : struct, Enum => string.Join(", ", Cache<TEnum>.Ordered);

    /// <summary>Parses a label case-insensitively, ignoring surrounding whitespace.</summary>
    public static bool TryParse<TEnum>(string? text, out TEnum value) where TEnum : struct, Enum
    {
        value = default;
        return !string.IsNullOrWhiteSpace(text) && Cache<TEnum>.ByLabel.TryGetValue(text.Trim(), out value);
    }

    private static class Cache<TEnum> where TEnum : struct, Enum
    {
        internal static readonly IReadOnlyDictionary<TEnum, string> ByValue;
        internal static readonly IReadOnlyDictionary<string, TEnum> ByLabel;
        internal static readonly IReadOnlyList<string> Ordered;

        static Cache()
        {
            var byValue = new Dictionary<TEnum, string>();
            var byLabel = new Dictionary<string, TEnum>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<string>();

            foreach (var field in typeof(TEnum).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var value = (TEnum)field.GetValue(null)!;
                var label = field.GetCustomAttribute<EnumMemberAttribute>()?.Value ?? field.Name;

                byValue[value] = label;
                byLabel[label] = value;
                ordered.Add(label);
            }

            ByValue = byValue;
            ByLabel = byLabel;
            Ordered = ordered;
        }
    }
}
