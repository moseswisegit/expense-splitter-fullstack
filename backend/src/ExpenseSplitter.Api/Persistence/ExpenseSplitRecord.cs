namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// How one member's share of an expense is stored.
/// </summary>
public sealed class ExpenseSplitRecord
{
    public Guid ExpenseId { get; set; }

    public Guid MemberId { get; set; }

    public decimal Share { get; set; }

    /// <summary>
    /// Rank among the shares of the expense.
    /// </summary>
    /// <remarks>
    /// An equal split hands its leftover cents to the first participants, so 100.00 over three
    /// members is 33.34 then 33.33 then 33.33. Reordering the shares on the way back would move a
    /// cent from one member to another, so the rank is stored.
    /// </remarks>
    public int Position { get; set; }
}
