using ExpenseSplitter.Domain;

namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// Translates between the stored records and the domain entities.
/// </summary>
/// <remarks>
/// Rebuilding a domain entity runs its constructor, so anything that reaches the domain from
/// storage has passed the same invariants as something freshly created: a row edited by hand into
/// an unbalanced expense fails here rather than silently skewing a balance sheet.
/// </remarks>
internal static class RecordMapping
{
    /// <summary>Rebuilds the domain group held by a record.</summary>
    public static Group ToDomain(this GroupRecord record) =>
        new(
            record.Id,
            record.Name,
            record.Members
                .OrderBy(member => member.Position)
                .Select(member => new Member(member.Id, member.Name)));

    /// <summary>Rebuilds the domain expense held by a record.</summary>
    public static Expense ToDomain(this ExpenseRecord record) =>
        new(
            record.Id,
            record.Description,
            record.Amount,
            record.PaidByMemberId,
            record.Splits
                .OrderBy(split => split.Position)
                .Select(split => new ExpenseSplit(split.MemberId, split.Share)));

    /// <summary>Builds the record that stores a newly created group.</summary>
    public static GroupRecord ToRecord(this Group group, DateTimeOffset createdAt) =>
        new()
        {
            Id = group.Id,
            Name = group.Name,
            CreatedAt = createdAt,
            Members = [.. group.Members.Select((member, position) => member.ToRecord(group.Id, position))],
        };

    /// <summary>Builds the record that stores a member of a group.</summary>
    public static MemberRecord ToRecord(this Member member, Guid groupId, int position) =>
        new()
        {
            Id = member.Id,
            GroupId = groupId,
            Name = member.Name,
            Position = position,
        };

    /// <summary>Builds the record that stores a newly created expense.</summary>
    public static ExpenseRecord ToRecord(this Expense expense, Guid groupId, DateTimeOffset createdAt) =>
        new()
        {
            Id = expense.Id,
            GroupId = groupId,
            Description = expense.Description,
            Amount = expense.Amount,
            PaidByMemberId = expense.PaidByMemberId,
            CreatedAt = createdAt,
            Splits =
            [
                .. expense.Splits.Select((split, position) => new ExpenseSplitRecord
                {
                    ExpenseId = expense.Id,
                    MemberId = split.MemberId,
                    Share = split.Share,
                    Position = position,
                }),
            ],
        };
}
