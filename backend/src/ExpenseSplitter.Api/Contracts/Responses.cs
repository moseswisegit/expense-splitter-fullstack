namespace ExpenseSplitter.Api.Contracts;

/// <summary>
/// A group as listed, without its members.
/// </summary>
/// <param name="Id">The group identifier.</param>
/// <param name="Name">The group name.</param>
/// <param name="MemberCount">How many members belong to the group.</param>
/// <param name="CreatedAt">When the group was created.</param>
public sealed record GroupSummaryDto(Guid Id, string Name, int MemberCount, DateTimeOffset CreatedAt);

/// <summary>
/// A group with its members, in membership order.
/// </summary>
/// <param name="Id">The group identifier.</param>
/// <param name="Name">The group name.</param>
/// <param name="Members">The members, in the order they joined.</param>
/// <param name="CreatedAt">When the group was created.</param>
public sealed record GroupDto(Guid Id, string Name, IReadOnlyList<MemberDto> Members, DateTimeOffset CreatedAt);

/// <summary>A member of a group.</summary>
/// <param name="Id">The member identifier.</param>
/// <param name="Name">The member display name.</param>
public sealed record MemberDto(Guid Id, string Name);

/// <summary>
/// An expense and how it was split.
/// </summary>
/// <remarks>
/// Money leaves the API as a string. Serialised as a JSON number it would be read back as a double
/// by most clients, and 0.1 has no exact double representation, so a few cents would drift out of
/// the balance sheet on the way through the wire.
/// </remarks>
/// <param name="Id">The expense identifier.</param>
/// <param name="Description">What the money was spent on.</param>
/// <param name="Amount">The amount paid, such as <c>"100.00"</c>.</param>
/// <param name="PaidByMemberId">The member who advanced the money.</param>
/// <param name="Splits">How the amount is spread over the members. The shares add up to <paramref name="Amount"/>.</param>
/// <param name="CreatedAt">When the expense was recorded.</param>
public sealed record ExpenseDto(
    Guid Id,
    string Description,
    string Amount,
    Guid PaidByMemberId,
    IReadOnlyList<SplitDto> Splits,
    DateTimeOffset CreatedAt);

/// <summary>The part of an expense a member is liable for.</summary>
/// <param name="MemberId">The member owing the share.</param>
/// <param name="Share">The amount owed, such as <c>"33.34"</c>.</param>
public sealed record SplitDto(Guid MemberId, string Share);

/// <summary>What a member is owed, or owes, across every expense of the group.</summary>
/// <param name="MemberId">The member the balance belongs to.</param>
/// <param name="MemberName">The member display name.</param>
/// <param name="NetBalance">Positive when the member is owed money, negative when they owe.</param>
public sealed record BalanceDto(Guid MemberId, string MemberName, string NetBalance);

/// <summary>A payment that moves the group closer to being settled.</summary>
/// <param name="FromMemberId">The member paying.</param>
/// <param name="FromMemberName">The display name of the member paying.</param>
/// <param name="ToMemberId">The member being paid.</param>
/// <param name="ToMemberName">The display name of the member being paid.</param>
/// <param name="Amount">The amount to transfer, always positive.</param>
public sealed record SettlementDto(
    Guid FromMemberId,
    string FromMemberName,
    Guid ToMemberId,
    string ToMemberName,
    string Amount);
