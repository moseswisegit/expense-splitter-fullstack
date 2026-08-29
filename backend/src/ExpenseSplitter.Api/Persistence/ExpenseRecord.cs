namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// How an expense is stored.
/// </summary>
public sealed class ExpenseRecord
{
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public Guid PaidByMemberId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<ExpenseSplitRecord> Splits { get; set; } = [];
}
