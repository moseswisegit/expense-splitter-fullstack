namespace ExpenseSplitter.Domain;

/// <summary>
/// What a member is owed, or owes, once every expense has been taken into account.
/// </summary>
/// <param name="MemberId">The member the balance belongs to.</param>
/// <param name="Amount">
/// The net position: positive when the member advanced more than their share and is owed money,
/// negative when they owe money, zero when they are settled.
/// </param>
public sealed record MemberBalance(Guid MemberId, decimal Amount);
