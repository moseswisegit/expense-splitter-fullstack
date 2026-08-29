namespace ExpenseSplitter.Domain;

/// <summary>
/// A single payment that moves a group closer to being settled.
/// </summary>
/// <param name="FromMemberId">The member paying.</param>
/// <param name="ToMemberId">The member being paid. Always different from <paramref name="FromMemberId"/>.</param>
/// <param name="Amount">The amount to transfer. Always positive and expressed in whole cents.</param>
public sealed record Settlement(Guid FromMemberId, Guid ToMemberId, decimal Amount);
