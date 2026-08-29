namespace ExpenseSplitter.Domain.Tests;

public class BalanceCalculatorTests
{
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Carol = Guid.NewGuid();
    private static readonly Guid Dave = Guid.NewGuid();

    [Fact]
    public void Calculate_WithoutExpenses_ReturnsNoBalance()
    {
        var balances = BalanceCalculator.Calculate([]);

        Assert.Empty(balances);
    }

    [Fact]
    public void Calculate_WithASingleEqualSplit_CreditsThePayerWithWhatTheOthersOwe()
    {
        var expenses = new[] { Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]) };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(60m, BalanceOf(balances, Alice));
        Assert.Equal(-30m, BalanceOf(balances, Bob));
        Assert.Equal(-30m, BalanceOf(balances, Carol));
    }

    [Fact]
    public void Calculate_WithUnequalShares_FollowsTheShares()
    {
        var expenses = new[]
        {
            Expense.SplitExactly(
                "Groceries",
                100m,
                Alice,
                [new ExpenseSplit(Alice, 70m), new ExpenseSplit(Bob, 30m)]),
        };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(30m, BalanceOf(balances, Alice));
        Assert.Equal(-30m, BalanceOf(balances, Bob));
    }

    [Fact]
    public void Calculate_WhenOneMemberPaysForTheWholeGroup_CarriesTheWholeCredit()
    {
        var expenses = new[] { Expense.SplitEqually("Hotel", 120m, Alice, [Alice, Bob, Carol, Dave]) };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(90m, BalanceOf(balances, Alice));
        Assert.Equal(-30m, BalanceOf(balances, Bob));
        Assert.Equal(-30m, BalanceOf(balances, Carol));
        Assert.Equal(-30m, BalanceOf(balances, Dave));
    }

    [Fact]
    public void Calculate_AccumulatesSeveralExpenses()
    {
        var expenses = new[]
        {
            Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]),
            Expense.SplitEqually("Taxi", 60m, Bob, [Alice, Bob, Carol]),
        };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(40m, BalanceOf(balances, Alice));
        Assert.Equal(10m, BalanceOf(balances, Bob));
        Assert.Equal(-50m, BalanceOf(balances, Carol));
    }

    [Fact]
    public void Calculate_ReturnsExactlyZeroWhenEveryoneSettledOut()
    {
        var expenses = new[]
        {
            Expense.SplitEqually("Dinner", 30m, Alice, [Alice, Bob, Carol]),
            Expense.SplitEqually("Taxi", 30m, Bob, [Alice, Bob, Carol]),
            Expense.SplitEqually("Museum", 30m, Carol, [Alice, Bob, Carol]),
        };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.All(balances, balance => Assert.Equal(0m, balance.Amount));
    }

    [Fact]
    public void Calculate_KeepsAMemberWhoOnlyOwesButNeverPaid()
    {
        var expenses = new[] { Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]) };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(3, balances.Count);
        Assert.Equal([Alice, Bob, Carol], balances.Select(balance => balance.MemberId));
    }

    [Fact]
    public void Calculate_ReturnsOneEntryPerMember()
    {
        var expenses = new[]
        {
            Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]),
            Expense.SplitEqually("Taxi", 60m, Bob, [Alice, Bob, Carol]),
        };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(3, balances.Count);
        Assert.Equal(balances.Count, balances.Select(balance => balance.MemberId).Distinct().Count());
    }

    [Fact]
    public void Calculate_ProducesBalancesThatCancelOut()
    {
        var expenses = new[]
        {
            Expense.SplitEqually("Dinner", 100m, Alice, [Alice, Bob, Carol]),
            Expense.SplitEqually("Taxi", 55.55m, Bob, [Bob, Carol, Dave]),
            Expense.SplitExactly("Gift", 40m, Carol, [new ExpenseSplit(Alice, 25m), new ExpenseSplit(Dave, 15m)]),
        };

        var balances = BalanceCalculator.Calculate(expenses);

        Assert.Equal(0m, balances.Sum(balance => balance.Amount));
    }

    [Fact]
    public void Calculate_RejectsANullExpenseSequence()
    {
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.Calculate(null!));
    }

    [Fact]
    public void Calculate_ForAGroup_GivesAZeroBalanceToAMemberWithoutAnyExpense()
    {
        var group = GroupOf(Alice, Bob, Carol, Dave);
        // Dave took part in nothing: he neither paid nor owes anything.
        var expenses = new[] { Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]) };

        var balances = BalanceCalculator.Calculate(group, expenses);

        Assert.Equal(0m, BalanceOf(balances, Dave));
    }

    [Fact]
    public void Calculate_ForAGroup_ReturnsOneBalancePerMemberInMembershipOrder()
    {
        var group = GroupOf(Alice, Bob, Carol, Dave);
        var expenses = new[] { Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]) };

        var balances = BalanceCalculator.Calculate(group, expenses);

        Assert.Equal([Alice, Bob, Carol, Dave], balances.Select(balance => balance.MemberId));
    }

    [Fact]
    public void Calculate_ForAGroupWithoutExpenses_ReturnsEveryMemberAtZero()
    {
        var group = GroupOf(Alice, Bob);

        var balances = BalanceCalculator.Calculate(group, []);

        Assert.Equal(2, balances.Count);
        Assert.All(balances, balance => Assert.Equal(0m, balance.Amount));
    }

    [Fact]
    public void Calculate_ForAGroup_KeepsTheAmountsOfTheExpenseOnlyOverload()
    {
        var group = GroupOf(Alice, Bob, Carol, Dave);
        var expenses = new[]
        {
            Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]),
            Expense.SplitEqually("Taxi", 60m, Bob, [Alice, Bob, Carol]),
        };

        var balances = BalanceCalculator.Calculate(group, expenses);

        foreach (var expected in BalanceCalculator.Calculate(expenses))
        {
            Assert.Equal(expected.Amount, BalanceOf(balances, expected.MemberId));
        }
    }

    [Fact]
    public void Calculate_ForAGroup_KeepsSomeoneWhoIsNotAMemberSoTheBalancesStillCancelOut()
    {
        // Dave is not in the group but shows up in an expense; dropping him would leave the
        // balances short of zero, which DebtSimplifier rejects outright.
        var group = GroupOf(Alice, Bob);
        var expenses = new[] { Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Dave]) };

        var balances = BalanceCalculator.Calculate(group, expenses);

        Assert.Equal([Alice, Bob, Dave], balances.Select(balance => balance.MemberId));
        Assert.Equal(0m, balances.Sum(balance => balance.Amount));
    }

    [Fact]
    public void Calculate_ForAGroup_RejectsANullGroup()
    {
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.Calculate(null!, []));
    }

    [Fact]
    public void Calculate_ForAGroup_RejectsANullExpenseSequence()
    {
        Assert.Throws<ArgumentNullException>(() => BalanceCalculator.Calculate(GroupOf(Alice), null!));
    }

    private static Group GroupOf(params Guid[] memberIds) =>
        new(Guid.NewGuid(), "Trip", memberIds.Select(id => new Member(id, $"Member {id:N}")));

    private static decimal BalanceOf(IReadOnlyList<MemberBalance> balances, Guid memberId) =>
        balances.Single(balance => balance.MemberId == memberId).Amount;
}
