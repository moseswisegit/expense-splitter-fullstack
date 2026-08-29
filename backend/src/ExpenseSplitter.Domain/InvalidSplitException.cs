using System.Globalization;

namespace ExpenseSplitter.Domain;

/// <summary>
/// Thrown when the shares of an expense do not add up to the expense amount.
/// </summary>
public sealed class InvalidSplitException : Exception
{
    /// <summary>
    /// Creates the exception for a mismatch between an expense amount and its shares.
    /// </summary>
    /// <param name="expectedTotal">The expense amount the shares should have added up to.</param>
    /// <param name="actualTotal">The sum of the shares that were provided.</param>
    public InvalidSplitException(decimal expectedTotal, decimal actualTotal)
        : base(string.Format(
            CultureInfo.InvariantCulture,
            "The shares add up to {0} but the expense amount is {1}; the difference is {2}.",
            actualTotal,
            expectedTotal,
            actualTotal - expectedTotal))
    {
        ExpectedTotal = expectedTotal;
        ActualTotal = actualTotal;
    }

    /// <summary>The expense amount the shares should have added up to.</summary>
    public decimal ExpectedTotal { get; }

    /// <summary>The sum of the shares that were provided.</summary>
    public decimal ActualTotal { get; }
}
