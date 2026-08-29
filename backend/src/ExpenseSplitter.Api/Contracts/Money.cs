using System.Globalization;

namespace ExpenseSplitter.Api.Contracts;

/// <summary>
/// Moves monetary amounts between <see cref="decimal"/> and the strings used on the wire.
/// </summary>
internal static class Money
{
    /// <summary>
    /// Formats an amount for the wire, always with two decimals and a dot.
    /// </summary>
    /// <remarks>
    /// The invariant culture is deliberate: a server running under a French locale would otherwise
    /// emit "33,34", which no client parses as a number.
    /// </remarks>
    public static string ToWire(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>
    /// Reads an amount coming from the wire.
    /// </summary>
    /// <remarks>
    /// Only a plain signed decimal is accepted: no thousands separator, no exponent, no currency
    /// symbol. Whether the amount is positive and lands on a whole cent is left to the domain,
    /// which is the authority on that and reports it as a field-level error.
    /// </remarks>
    /// <param name="text">The text to read.</param>
    /// <param name="amount">The parsed amount when the text is well formed.</param>
    /// <returns><see langword="true"/> when the text is a well-formed amount.</returns>
    public static bool TryParse(string? text, out decimal amount) =>
        decimal.TryParse(
            text,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out amount);
}
