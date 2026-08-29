namespace ExpenseSplitter.Api.Tests;

/// <summary>
/// Walks the path a client actually takes: create a group, record what was spent, read back where
/// everyone stands and who should pay whom.
/// </summary>
public class ExpenseFlowTests(ExpenseSplitterApiFactory factory) : IClassFixture<ExpenseSplitterApiFactory>
{
    [Fact]
    public async Task AnEqualSplitLeavesThePayerOwedWhatTheOthersOwe()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Lisbon", "Alice", "Bob", "Carol");
        var (alice, bob, carol) = (group.Members[0], group.Members[1], group.Members[2]);

        var expense = await client.AddEqualExpenseAsync(group.Id, "Dinner", "90.00", alice.Id);

        Assert.Equal(["30.00", "30.00", "30.00"], expense.Splits.Select(split => split.Share));

        var balances = await client.GetBalancesAsync(group.Id);

        Assert.Equal("60.00", BalanceOf(balances, alice.Id));
        Assert.Equal("-30.00", BalanceOf(balances, bob.Id));
        Assert.Equal("-30.00", BalanceOf(balances, carol.Id));

        var settlements = await client.GetSettlementsAsync(group.Id);

        // Both debtors owe the same amount, and the simplifier breaks that tie on the member
        // identifier, which is a fresh GUID here. Only the set of payments is fixed.
        Assert.Equal(2, settlements.Length);
        Assert.All(settlements, settlement => Assert.Equal(alice.Id, settlement.ToMemberId));
        Assert.All(settlements, settlement => Assert.Equal("30.00", settlement.Amount));
        Assert.Equal(
            new[] { bob.Id, carol.Id }.Order(),
            settlements.Select(settlement => settlement.FromMemberId).Order());
    }

    [Fact]
    public async Task SeveralExpensesAccumulateIntoASettlementThatSquaresTheGroupUp()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Road trip", "Alice", "Bob", "Carol");
        var (alice, bob, carol) = (group.Members[0], group.Members[1], group.Members[2]);

        await client.AddEqualExpenseAsync(group.Id, "Dinner", "90.00", alice.Id);
        await client.AddEqualExpenseAsync(group.Id, "Taxi", "60.00", bob.Id);

        var balances = await client.GetBalancesAsync(group.Id);

        Assert.Equal("40.00", BalanceOf(balances, alice.Id));
        Assert.Equal("10.00", BalanceOf(balances, bob.Id));
        Assert.Equal("-50.00", BalanceOf(balances, carol.Id));

        var settlements = await client.GetSettlementsAsync(group.Id);

        // Carol is the only debtor, so she pays each creditor exactly what they are owed.
        Assert.All(settlements, settlement => Assert.Equal(carol.Id, settlement.FromMemberId));
        Assert.Equal("40.00", AmountPaidTo(settlements, alice.Id));
        Assert.Equal("10.00", AmountPaidTo(settlements, bob.Id));
    }

    [Fact]
    public async Task AnAmountThatDoesNotDivideEvenlyHandsTheLeftoverCentsToTheFirstMembers()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Split the bill", "Alice", "Bob", "Carol");

        var expense = await client.AddEqualExpenseAsync(group.Id, "Dinner", "100.00", group.Members[0].Id);

        Assert.Equal(["33.34", "33.33", "33.33"], expense.Splits.Select(split => split.Share));

        // The cent must survive the round trip through SQLite, not just the response that created it.
        var stored = Assert.Single(await client.GetExpensesAsync(group.Id));

        Assert.Equal(["33.34", "33.33", "33.33"], stored.Splits.Select(split => split.Share));
        Assert.Equal("100.00", stored.Amount);

        var balances = await client.GetBalancesAsync(group.Id);

        Assert.Equal("66.66", BalanceOf(balances, group.Members[0].Id));
        Assert.Equal("-33.33", BalanceOf(balances, group.Members[1].Id));
        Assert.Equal("-33.33", BalanceOf(balances, group.Members[2].Id));
    }

    [Fact]
    public async Task ACustomSplitFollowsTheSharesItWasGiven()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Groceries", "Alice", "Bob");
        var (alice, bob) = (group.Members[0], group.Members[1]);

        var response = await client.PostCustomExpenseAsync(
            group.Id,
            "Groceries",
            "100.00",
            alice.Id,
            (alice.Id, "70.00"),
            (bob.Id, "30.00"));

        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

        var balances = await client.GetBalancesAsync(group.Id);

        Assert.Equal("30.00", BalanceOf(balances, alice.Id));
        Assert.Equal("-30.00", BalanceOf(balances, bob.Id));
    }

    [Fact]
    public async Task AGroupThatOwesNothingHasNothingToSettle()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Even", "Alice", "Bob");

        await client.AddEqualExpenseAsync(group.Id, "Dinner", "30.00", group.Members[0].Id);
        await client.AddEqualExpenseAsync(group.Id, "Taxi", "30.00", group.Members[1].Id);

        Assert.All(await client.GetBalancesAsync(group.Id), balance => Assert.Equal("0.00", balance.NetBalance));
        Assert.Empty(await client.GetSettlementsAsync(group.Id));
    }

    [Fact]
    public async Task AMemberWhoTookPartInNothingIsStillReportedAtZero()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Latecomer", "Alice", "Bob");

        await client.AddEqualExpenseAsync(group.Id, "Dinner", "40.00", group.Members[0].Id);

        // Dave joins after the expense, so he owes nothing, but a screen showing the whole group
        // still needs a line for him.
        var dave = await client.AddMemberAsync(group.Id, "Dave");
        var balances = await client.GetBalancesAsync(group.Id);

        Assert.Equal("0.00", BalanceOf(balances, dave.Id));
        Assert.Equal("Dave", balances.Single(balance => balance.MemberId == dave.Id).MemberName);
        Assert.Equal([.. group.Members.Select(member => member.Id), dave.Id], balances.Select(b => b.MemberId));
    }

    [Fact]
    public async Task ANewMemberJoinsAtTheEndOfTheGroup()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Growing", "Alice");

        var bob = await client.AddMemberAsync(group.Id, "Bob");
        var carol = await client.AddMemberAsync(group.Id, "Carol");

        var members = (await client.GetGroupAsync(group.Id)).Members;

        Assert.Equal(["Alice", "Bob", "Carol"], members.Select(member => member.Name));
        Assert.Equal([group.Members[0].Id, bob.Id, carol.Id], members.Select(member => member.Id));
    }

    [Fact]
    public async Task ListingGroupsReportsHowManyMembersEachHas()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Counted", "Alice", "Bob");

        var summary = (await client.ListGroupsAsync()).Single(candidate => candidate.Id == group.Id);

        Assert.Equal("Counted", summary.Name);
        Assert.Equal(2, summary.MemberCount);
        Assert.Equal(group.CreatedAt, summary.CreatedAt);
    }

    private static string BalanceOf(IEnumerable<BalanceDto> balances, Guid memberId) =>
        balances.Single(balance => balance.MemberId == memberId).NetBalance;

    private static string AmountPaidTo(IEnumerable<SettlementDto> settlements, Guid memberId) =>
        settlements.Single(settlement => settlement.ToMemberId == memberId).Amount;
}
