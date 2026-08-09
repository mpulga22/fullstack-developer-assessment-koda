using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ProjectTracker.Api.Data.Conversions;

/// <summary>
/// Stores a <see cref="DateTimeOffset"/> as UTC ticks.
/// </summary>
/// <remarks>
/// SQLite has no native <see cref="DateTimeOffset"/> type. EF's default text mapping
/// cannot appear in an <c>ORDER BY</c>, and the built-in
/// <see cref="DateTimeOffsetToBinaryConverter"/> both sorts by local time and rounds
/// to the millisecond — so a task read back from the database would not equal the one
/// just returned from a create.
/// <para>
/// UTC ticks are lossless and sort chronologically as plain integers. Values come back
/// with a zero offset, which is correct here: the application only ever stores UTC.
/// </para>
/// </remarks>
public sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    public UtcTicksConverter()
        : base(value => value.UtcTicks, ticks => new DateTimeOffset(ticks, TimeSpan.Zero))
    {
    }
}
