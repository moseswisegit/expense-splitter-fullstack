namespace ExpenseSplitter.Domain;

/// <summary>
/// Turns net balances into the short list of payments that squares a group up.
/// </summary>
public static class DebtSimplifier
{
    /// <summary>
    /// Computes a minimal-sized set of payments that brings every balance back to zero.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The members are split into creditors (positive balance) and debtors (negative balance), each
    /// held in a max-heap keyed on the amount left to settle. At every step the largest creditor is
    /// paired with the largest debtor and the smaller of the two amounts changes hands, which zeroes
    /// out at least one of them; whoever still has a remainder goes back into their heap.
    /// </para>
    /// <para>
    /// Because each step retires at least one member and the final step retires two — the balances
    /// add up to zero, so the last creditor and the last debtor cancel out exactly — the plan holds
    /// at most <c>n - 1</c> payments for <c>n</c> members with a non-zero balance. That is the best
    /// any plan can do in general, though the greedy pairing is not guaranteed to reach the true
    /// optimum on every input: finding the smallest possible set of payments is NP-hard, since it
    /// amounts to carving the members into as many self-settling subsets as possible.
    /// </para>
    /// <para>
    /// A member holds a single balance, so nobody sits in both heaps and no payment ever goes from a
    /// member to themselves. Amounts are <see cref="decimal"/>, so the payments recombine into the
    /// balances to the cent with no rounding drift. Ties are broken on the member identifier, which
    /// makes the output reproducible for a given input.
    /// </para>
    /// <para>
    /// Runs in O(n log n) time and O(n) space, with n the number of members holding a non-zero
    /// balance: each of them is pushed onto a heap once at the start and at most once per payment.
    /// </para>
    /// </remarks>
    /// <param name="balances">
    /// The net balance of each member, typically from
    /// <see cref="BalanceCalculator.Calculate(IEnumerable{Expense})"/> or
    /// <see cref="BalanceCalculator.Calculate(Group, IEnumerable{Expense})"/>.
    /// A member may appear only once, and the balances must add up to zero.
    /// </param>
    /// <returns>
    /// The payments to make, in the order the algorithm settles them. Empty when the group is
    /// already even.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="balances"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// A member appears more than once, or the balances do not add up to zero.
    /// </exception>
    public static IReadOnlyList<Settlement> Simplify(IEnumerable<MemberBalance> balances)
    {
        ArgumentNullException.ThrowIfNull(balances);

        var snapshot = balances.ToArray();

        if (snapshot.Select(balance => balance.MemberId).Distinct().Count() != snapshot.Length)
        {
            throw new ArgumentException("A member cannot hold two balances.", nameof(balances));
        }

        if (snapshot.Sum(balance => balance.Amount) != 0m)
        {
            throw new ArgumentException(
                "Balances must add up to zero: every euro owed is a euro owed to someone.",
                nameof(balances));
        }

        var creditors = BuildHeap(snapshot.Where(b => b.Amount > 0m).Select(b => (b.MemberId, b.Amount)));
        var debtors = BuildHeap(snapshot.Where(b => b.Amount < 0m).Select(b => (b.MemberId, -b.Amount)));

        var settlements = new List<Settlement>();

        while (creditors.Count > 0 && debtors.Count > 0)
        {
            var (creditorId, credit) = creditors.Dequeue();
            var (debtorId, debt) = debtors.Dequeue();
            var payment = Math.Min(credit, debt);

            settlements.Add(new Settlement(debtorId, creditorId, payment));

            if (credit > payment)
            {
                Push(creditors, creditorId, credit - payment);
            }

            if (debt > payment)
            {
                Push(debtors, debtorId, debt - payment);
            }
        }

        return settlements;
    }

    /// <summary>
    /// Builds a heap that hands back the largest outstanding amount first.
    /// </summary>
    private static PriorityQueue<(Guid MemberId, decimal Amount), (decimal, Guid)> BuildHeap(
        IEnumerable<(Guid MemberId, decimal Amount)> entries)
    {
        var heap = new PriorityQueue<(Guid MemberId, decimal Amount), (decimal, Guid)>();

        foreach (var (memberId, amount) in entries)
        {
            Push(heap, memberId, amount);
        }

        return heap;
    }

    /// <summary>
    /// Pushes an outstanding amount onto a heap, largest first and ties broken on the member id.
    /// </summary>
    private static void Push(
        PriorityQueue<(Guid MemberId, decimal Amount), (decimal, Guid)> heap,
        Guid memberId,
        decimal amount) =>
        heap.Enqueue((memberId, amount), (-amount, memberId));
}
