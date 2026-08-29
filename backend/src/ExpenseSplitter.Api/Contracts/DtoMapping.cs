using ExpenseSplitter.Api.Persistence;
using ExpenseSplitter.Domain;

namespace ExpenseSplitter.Api.Contracts;

/// <summary>
/// Turns what is stored, and what the domain computes, into the shapes the API publishes.
/// </summary>
internal static class DtoMapping
{
    /// <summary>Describes a group without listing its members.</summary>
    public static GroupSummaryDto ToSummaryDto(this GroupRecord record) =>
        new(record.Id, record.Name, record.Members.Count, record.CreatedAt);

    /// <summary>Describes a group and its members, in membership order.</summary>
    public static GroupDto ToDto(this GroupRecord record) =>
        new(
            record.Id,
            record.Name,
            [.. record.Members.OrderBy(member => member.Position).Select(member => member.ToDto())],
            record.CreatedAt);

    /// <summary>Describes a member.</summary>
    public static MemberDto ToDto(this MemberRecord record) => new(record.Id, record.Name);

    /// <summary>Describes an expense and its shares, in split order.</summary>
    public static ExpenseDto ToDto(this ExpenseRecord record) =>
        new(
            record.Id,
            record.Description,
            Money.ToWire(record.Amount),
            record.PaidByMemberId,
            [
                .. record.Splits
                    .OrderBy(split => split.Position)
                    .Select(split => new SplitDto(split.MemberId, Money.ToWire(split.Share))),
            ],
            record.CreatedAt);

    /// <summary>Describes a computed balance, resolving the member name against the group.</summary>
    public static BalanceDto ToDto(this MemberBalance balance, IReadOnlyDictionary<Guid, string> memberNames) =>
        new(balance.MemberId, NameOf(memberNames, balance.MemberId), Money.ToWire(balance.Amount));

    /// <summary>Describes a computed settlement, resolving both member names against the group.</summary>
    public static SettlementDto ToDto(this Settlement settlement, IReadOnlyDictionary<Guid, string> memberNames) =>
        new(
            settlement.FromMemberId,
            NameOf(memberNames, settlement.FromMemberId),
            settlement.ToMemberId,
            NameOf(memberNames, settlement.ToMemberId),
            Money.ToWire(settlement.Amount));

    /// <summary>
    /// Resolves a member name, falling back to the identifier.
    /// </summary>
    /// <remarks>
    /// Writing an expense checks that every member it names belongs to the group, so the lookup
    /// always succeeds through the API. The fallback covers the balance calculator's own guard: it
    /// reports anyone named by an expense without belonging to the group, rather than dropping them
    /// and leaving the balances short of zero. Should data ever reach that state, the endpoint
    /// still answers and the stranger is visible instead of crashing the request.
    /// </remarks>
    private static string NameOf(IReadOnlyDictionary<Guid, string> memberNames, Guid memberId) =>
        memberNames.TryGetValue(memberId, out var name) ? name : memberId.ToString();
}
