using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// Stores a monetary amount as a whole number of cents.
/// </summary>
/// <remarks>
/// SQLite has no decimal type. Left alone, EF Core falls back to TEXT, which round-trips the value
/// but compares and orders it as a string, so "9.00" sorts after "10.00". An integer number of
/// cents avoids that: the domain already guarantees every amount is a whole number of cents, so
/// the conversion is exact in both directions and the column stays sortable.
/// </remarks>
public sealed class MoneyToCentsConverter : ValueConverter<decimal, long>
{
    /// <summary>Creates the converter.</summary>
    public MoneyToCentsConverter()
        : base(
            amount => decimal.ToInt64(decimal.Round(amount * 100m)),
            cents => cents / 100m)
    {
    }
}
