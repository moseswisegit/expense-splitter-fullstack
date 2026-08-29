namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// How a group is stored.
/// </summary>
/// <remarks>
/// The storage model is deliberately separate from <see cref="Domain.Group"/>: the domain entity
/// validates in its constructor and hands out read-only collections, which leaves no seam for a
/// materialiser to fill in. Keeping them apart also gives storage a place for the data the domain
/// has no opinion on, such as <see cref="CreatedAt"/>.
/// </remarks>
public sealed class GroupRecord
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public List<MemberRecord> Members { get; set; } = [];

    public List<ExpenseRecord> Expenses { get; set; } = [];
}
