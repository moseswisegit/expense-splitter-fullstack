namespace ExpenseSplitter.Domain;

/// <summary>
/// Turns a list of expenses into the net position of every member involved.
/// </summary>
public static class BalanceCalculator
{
    /// <summary>
    /// Computes each member's net balance, that is what they paid minus what they owe.
    /// </summary>
    /// <remarks>
    /// Every member named by an expense gets an entry, including one who only ever owed money and
    /// one whose payments happen to match their shares exactly. Because each expense credits its
    /// payer with the very amount it debits from the shares, the balances always add up to zero.
    /// Members come out in the order they were first met, which keeps the result reproducible.
    /// Runs in O(n) over the total number of shares.
    /// </remarks>
    /// <param name="expenses">The expenses to take into account. May be empty.</param>
    /// <returns>One balance per member involved in the expenses.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expenses"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<MemberBalance> Calculate(IEnumerable<Expense> expenses)
    {
        ArgumentNullException.ThrowIfNull(expenses);

        // A Dictionary keeps insertion order only by accident, so the order is tracked explicitly.
        var order = new List<Guid>();
        var amounts = new Dictionary<Guid, decimal>();

        void Add(Guid memberId, decimal amount)
        {
            if (!amounts.ContainsKey(memberId))
            {
                order.Add(memberId);
                amounts[memberId] = 0m;
            }

            amounts[memberId] += amount;
        }

        foreach (var expense in expenses)
        {
            Add(expense.PaidByMemberId, expense.Amount);

            foreach (var split in expense.Splits)
            {
                Add(split.MemberId, -split.Share);
            }
        }

        return [.. order.Select(memberId => new MemberBalance(memberId, amounts[memberId]))];
    }

    /// <summary>
    /// Computes each member's net balance, listing every member of the group.
    /// </summary>
    /// <remarks>
    /// Same computation as <see cref="Calculate(IEnumerable{Expense})"/>, only the roster is wider:
    /// a member who took part in nothing is reported at zero rather than left out, which is what a
    /// screen showing the whole group needs. Members come out in membership order.
    /// <para>
    /// Anyone named by an expense without belonging to the group is still reported, after the
    /// members. Dropping them would leave the balances short of zero and
    /// <see cref="DebtSimplifier.Simplify"/> would refuse the result, so a stale membership surfaces
    /// as an unexpected member rather than as a rejected settlement.
    /// </para>
    /// </remarks>
    /// <param name="group">The group whose members must all be reported.</param>
    /// <param name="expenses">The expenses to take into account. May be empty.</param>
    /// <returns>One balance per group member, followed by any non-member named by an expense.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="group"/> or <paramref name="expenses"/> is <see langword="null"/>.
    /// </exception>
    public static IReadOnlyList<MemberBalance> Calculate(Group group, IEnumerable<Expense> expenses)
    {
        ArgumentNullException.ThrowIfNull(group);

        var calculated = Calculate(expenses);
        var byMember = calculated.ToDictionary(balance => balance.MemberId);
        var memberIds = group.Members.Select(member => member.Id).ToHashSet();

        return
        [
            .. group.Members.Select(member => byMember.TryGetValue(member.Id, out var balance)
                ? balance
                : new MemberBalance(member.Id, 0m)),
            .. calculated.Where(balance => !memberIds.Contains(balance.MemberId)),
        ];
    }
}
