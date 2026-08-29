namespace ExpenseSplitter.Domain.Tests;

public class DebtSimplifierTests
{
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Carol = Guid.NewGuid();
    private static readonly Guid Dave = Guid.NewGuid();
    private static readonly Guid Erin = Guid.NewGuid();

    [Fact]
    public void Simplify_WithoutBalances_SettlesNothing()
    {
        Assert.Empty(DebtSimplifier.Simplify([]));
    }

    [Fact]
    public void Simplify_WhenTheGroupIsAlreadyEven_SettlesNothing()
    {
        MemberBalance[] balances = [new(Alice, 0m), new(Bob, 0m), new(Carol, 0m)];

        Assert.Empty(DebtSimplifier.Simplify(balances));
    }

    [Fact]
    public void Simplify_WithOneDebtorAndOneCreditor_ProducesASinglePayment()
    {
        MemberBalance[] balances = [new(Alice, 30m), new(Bob, -30m)];

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal([new Settlement(Bob, Alice, 30m)], settlements);
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_WithOneCreditorAndSeveralDebtors_PaysTheCreditorInFull()
    {
        MemberBalance[] balances = [new(Alice, 60m), new(Bob, -30m), new(Carol, -30m)];

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal(2, settlements.Count);
        Assert.All(settlements, settlement => Assert.Equal(Alice, settlement.ToMemberId));
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_WithOneDebtorAndSeveralCreditors_CollectsFromTheSingleDebtor()
    {
        MemberBalance[] balances = [new(Alice, 30m), new(Bob, 20m), new(Carol, -50m)];

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal(2, settlements.Count);
        Assert.All(settlements, settlement => Assert.Equal(Carol, settlement.FromMemberId));
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_IgnoresMembersWhoAreAlreadySettled()
    {
        MemberBalance[] balances = [new(Alice, 30m), new(Bob, 0m), new(Carol, -30m)];

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal([new Settlement(Carol, Alice, 30m)], settlements);
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_WithAMixOfCreditorsAndDebtors_SettlesEveryone()
    {
        MemberBalance[] balances =
        [
            new(Alice, 40m),
            new(Bob, 10m),
            new(Carol, -50m),
            new(Dave, 25m),
            new(Erin, -25m),
        ];

        var settlements = DebtSimplifier.Simplify(balances);

        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_KeepsTheCentsExactOnBalancesThatDoNotDivideEvenly()
    {
        // 100.00 shared between three members: 33.34 / 33.33 / 33.33, paid up front by Alice.
        var expenses = new[] { Expense.SplitEqually("Dinner", 100m, Alice, [Alice, Bob, Carol]) };
        var balances = BalanceCalculator.Calculate(expenses);

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal(66.66m, BalanceOf(balances, Alice));
        Assert.Equal(66.66m, settlements.Sum(settlement => settlement.Amount));
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_NeverProducesMoreThanOneTransactionPerUnsettledMemberMinusOne()
    {
        MemberBalance[] balances =
        [
            new(Alice, 100m),
            new(Bob, -20m),
            new(Carol, -30m),
            new(Dave, -50m),
            new(Erin, 0m),
        ];

        var settlements = DebtSimplifier.Simplify(balances);

        Assert.Equal(3, settlements.Count);
        AssertSettles(balances, settlements);
    }

    [Fact]
    public void Simplify_IsDeterministic()
    {
        MemberBalance[] balances = [new(Alice, 25m), new(Bob, 25m), new(Carol, -25m), new(Dave, -25m)];

        Assert.Equal(DebtSimplifier.Simplify(balances), DebtSimplifier.Simplify(balances));
    }

    [Fact]
    public void Simplify_RejectsBalancesThatDoNotCancelOut()
    {
        MemberBalance[] balances = [new(Alice, 30m), new(Bob, -20m)];

        var exception = Assert.Throws<ArgumentException>(() => DebtSimplifier.Simplify(balances));

        Assert.Equal("balances", exception.ParamName);
    }

    [Fact]
    public void Simplify_RejectsTheSameMemberTwice()
    {
        MemberBalance[] balances = [new(Alice, 30m), new(Alice, -30m)];

        var exception = Assert.Throws<ArgumentException>(() => DebtSimplifier.Simplify(balances));

        Assert.Equal("balances", exception.ParamName);
    }

    [Fact]
    public void Simplify_RejectsANullBalanceSequence()
    {
        Assert.Throws<ArgumentNullException>(() => DebtSimplifier.Simplify(null!));
    }

    /// <summary>
    /// Checks the properties every settlement plan must hold, whatever the balances it came from.
    /// </summary>
    private static void AssertSettles(IReadOnlyList<MemberBalance> balances, IReadOnlyList<Settlement> settlements)
    {
        Assert.All(settlements, settlement => Assert.True(settlement.Amount > 0m, "A payment must be positive."));

        Assert.All(settlements, settlement =>
            Assert.False(settlement.FromMemberId == settlement.ToMemberId, "A member cannot pay themselves."));

        foreach (var creditor in balances.Where(balance => balance.Amount > 0m))
        {
            var received = settlements
                .Where(settlement => settlement.ToMemberId == creditor.MemberId)
                .Sum(settlement => settlement.Amount);

            Assert.Equal(creditor.Amount, received);
        }

        foreach (var debtor in balances.Where(balance => balance.Amount < 0m))
        {
            var paid = settlements
                .Where(settlement => settlement.FromMemberId == debtor.MemberId)
                .Sum(settlement => settlement.Amount);

            Assert.Equal(-debtor.Amount, paid);
        }

        foreach (var settled in balances.Where(balance => balance.Amount == 0m))
        {
            Assert.DoesNotContain(
                settlements,
                settlement => settlement.FromMemberId == settled.MemberId
                    || settlement.ToMemberId == settled.MemberId);
        }

        var unsettledCount = balances.Count(balance => balance.Amount != 0m);
        Assert.True(
            settlements.Count <= Math.Max(0, unsettledCount - 1),
            $"Expected at most {Math.Max(0, unsettledCount - 1)} transactions but got {settlements.Count}.");
    }

    private static decimal BalanceOf(IReadOnlyList<MemberBalance> balances, Guid memberId) =>
        balances.Single(balance => balance.MemberId == memberId).Amount;
}
