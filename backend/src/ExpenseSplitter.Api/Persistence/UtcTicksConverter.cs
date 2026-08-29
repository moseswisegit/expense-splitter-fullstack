using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// Stores an instant as a whole number of UTC ticks.
/// </summary>
/// <remarks>
/// SQLite rejects <see cref="DateTimeOffset"/> outright in an ORDER BY clause, so a stored
/// creation date could not be used to sort. Ticks are an integer: exactly comparable, exactly
/// sortable, and lossless for the instants this API writes, which always come from
/// <see cref="TimeProvider.GetUtcNow"/> and therefore carry no offset of their own.
/// </remarks>
public sealed class UtcTicksConverter : ValueConverter<DateTimeOffset, long>
{
    /// <summary>Creates the converter.</summary>
    public UtcTicksConverter()
        : base(
            instant => instant.UtcTicks,
            ticks => new DateTimeOffset(ticks, TimeSpan.Zero))
    {
    }
}
