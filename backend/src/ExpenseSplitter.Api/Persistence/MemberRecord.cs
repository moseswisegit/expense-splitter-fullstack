namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// How a member is stored.
/// </summary>
public sealed class MemberRecord
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Rank in the membership order.
    /// </summary>
    /// <remarks>
    /// A table has no inherent order, yet the domain promises members "in the order they joined"
    /// and <see cref="Domain.BalanceCalculator.Calculate(Domain.Group, IEnumerable{Domain.Expense})"/>
    /// reports balances in that same order. Storing the rank keeps that order across a round trip
    /// instead of leaving it to whatever SQLite happens to return.
    /// </remarks>
    public int Position { get; set; }
}
