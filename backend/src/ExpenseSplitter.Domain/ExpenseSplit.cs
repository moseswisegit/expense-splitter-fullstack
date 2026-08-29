namespace ExpenseSplitter.Domain;

/// <summary>
/// The part of an expense that a single member is liable for.
/// </summary>
/// <param name="MemberId">The member owing the share.</param>
/// <param name="Share">The amount owed, expressed in whole cents and never negative.</param>
public sealed record ExpenseSplit(Guid MemberId, decimal Share);
