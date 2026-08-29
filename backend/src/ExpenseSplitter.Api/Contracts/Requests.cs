namespace ExpenseSplitter.Api.Contracts;

/// <summary>The body of a request creating a group.</summary>
/// <param name="Name">The group name.</param>
/// <param name="MemberNames">The names of the founding members. May be empty.</param>
public sealed record CreateGroupRequest(string? Name, IReadOnlyList<string?>? MemberNames);

/// <summary>The body of a request adding a member to a group.</summary>
/// <param name="Name">The member display name.</param>
public sealed record AddMemberRequest(string? Name);

/// <summary>The body of a request recording an expense.</summary>
/// <remarks>
/// Every field is nullable so that a missing one is reported as a validation error rather than
/// silently read as an empty string. Amounts and identifiers stay as strings on the way in for the
/// same reason: bound as <see cref="decimal"/> or <see cref="Guid"/>, a malformed value would fail
/// inside the JSON deserialiser and escape as a bare 400 instead of a field-level error.
/// </remarks>
/// <param name="Description">What the money was spent on.</param>
/// <param name="Amount">The amount paid, as a decimal string such as <c>"33.34"</c>.</param>
/// <param name="PaidByMemberId">The member who advanced the money.</param>
/// <param name="SplitType">Either <c>equal</c> or <c>custom</c>.</param>
/// <param name="CustomSplits">The explicit shares. Required when <paramref name="SplitType"/> is <c>custom</c>.</param>
public sealed record CreateExpenseRequest(
    string? Description,
    string? Amount,
    string? PaidByMemberId,
    string? SplitType,
    IReadOnlyList<CustomSplitRequest?>? CustomSplits);

/// <summary>One explicit share inside a custom split.</summary>
/// <param name="MemberId">The member owing the share.</param>
/// <param name="Share">The amount owed, as a decimal string.</param>
public sealed record CustomSplitRequest(string? MemberId, string? Share);
