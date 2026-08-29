namespace ExpenseSplitter.Domain.Tests;

public class ExpenseTests
{
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Carol = Guid.NewGuid();

    [Fact]
    public void SplitEqually_DividesTheAmountAcrossParticipants()
    {
        var expense = Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Bob, Carol]);

        Assert.Equal(
            [new ExpenseSplit(Alice, 30m), new ExpenseSplit(Bob, 30m), new ExpenseSplit(Carol, 30m)],
            expense.Splits);
    }

    [Fact]
    public void SplitEqually_GivesTheLeftoverCentsToTheFirstParticipants()
    {
        var expense = Expense.SplitEqually("Dinner", 100m, Alice, [Alice, Bob, Carol]);

        Assert.Equal(
            [new ExpenseSplit(Alice, 33.34m), new ExpenseSplit(Bob, 33.33m), new ExpenseSplit(Carol, 33.33m)],
            expense.Splits);
        Assert.Equal(100m, expense.Splits.Sum(split => split.Share));
    }

    [Fact]
    public void SplitEqually_KeepsTheTotalExactWhateverTheParticipantCount()
    {
        foreach (var participantCount in Enumerable.Range(1, 12))
        {
            var participants = Enumerable.Range(0, participantCount).Select(_ => Guid.NewGuid()).ToArray();

            var expense = Expense.SplitEqually("Dinner", 100m, participants[0], participants);

            Assert.Equal(100m, expense.Splits.Sum(split => split.Share));
        }
    }

    [Fact]
    public void SplitEqually_WithASingleParticipant_AssignsTheWholeAmount()
    {
        var expense = Expense.SplitEqually("Taxi", 42.50m, Alice, [Alice]);

        Assert.Equal([new ExpenseSplit(Alice, 42.50m)], expense.Splits);
    }

    [Fact]
    public void SplitEqually_RejectsAnEmptyParticipantList()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitEqually("Dinner", 90m, Alice, []));

        Assert.Equal("participantIds", exception.ParamName);
    }

    [Fact]
    public void SplitEqually_RejectsDuplicateParticipants()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitEqually("Dinner", 90m, Alice, [Alice, Alice]));

        Assert.Equal("participantIds", exception.ParamName);
    }

    [Fact]
    public void SplitExactly_KeepsTheProvidedShares()
    {
        var expense = Expense.SplitExactly(
            "Groceries",
            100m,
            Alice,
            [new ExpenseSplit(Alice, 70m), new ExpenseSplit(Bob, 30m)]);

        Assert.NotEqual(Guid.Empty, expense.Id);
        Assert.Equal("Groceries", expense.Description);
        Assert.Equal(100m, expense.Amount);
        Assert.Equal(Alice, expense.PaidByMemberId);
        Assert.Equal([new ExpenseSplit(Alice, 70m), new ExpenseSplit(Bob, 30m)], expense.Splits);
    }

    [Theory]
    [InlineData(99.99)]
    [InlineData(100.01)]
    [InlineData(0.01)]
    public void SplitExactly_RejectsSharesThatDoNotSumToTheAmount(double bobShareAsDouble)
    {
        var bobShare = (decimal)bobShareAsDouble;

        var exception = Assert.Throws<InvalidSplitException>(
            () => Expense.SplitExactly("Groceries", 100m, Alice, [new ExpenseSplit(Bob, bobShare)]));

        Assert.Equal(100m, exception.ExpectedTotal);
        Assert.Equal(bobShare, exception.ActualTotal);
    }

    [Fact]
    public void SplitExactly_AcceptsSharesThatSumToTheAmountToTheCent()
    {
        var expense = Expense.SplitExactly(
            "Groceries",
            100m,
            Alice,
            [new ExpenseSplit(Alice, 33.34m), new ExpenseSplit(Bob, 33.33m), new ExpenseSplit(Carol, 33.33m)]);

        Assert.Equal(100m, expense.Splits.Sum(split => split.Share));
    }

    [Fact]
    public void SplitExactly_AcceptsAZeroShare()
    {
        var expense = Expense.SplitExactly(
            "Groceries",
            100m,
            Alice,
            [new ExpenseSplit(Alice, 100m), new ExpenseSplit(Bob, 0m)]);

        Assert.Equal(2, expense.Splits.Count);
    }

    [Fact]
    public void SplitExactly_RejectsANegativeShare()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitExactly(
                "Groceries",
                100m,
                Alice,
                [new ExpenseSplit(Alice, 110m), new ExpenseSplit(Bob, -10m)]));

        Assert.Equal("splits", exception.ParamName);
    }

    [Fact]
    public void SplitExactly_RejectsASubCentShare()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitExactly(
                "Groceries",
                100m,
                Alice,
                [new ExpenseSplit(Alice, 99.995m), new ExpenseSplit(Bob, 0.005m)]));

        Assert.Equal("splits", exception.ParamName);
    }

    [Fact]
    public void Constructor_RejectsEmptyId()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.Empty, "Dinner", 90m, Alice, [new ExpenseSplit(Alice, 90m)]));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankDescription(string? description)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), description!, 90m, Alice, [new ExpenseSplit(Alice, 90m)]));

        Assert.Equal("description", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_RejectsANonPositiveAmount(double amountAsDouble)
    {
        var amount = (decimal)amountAsDouble;

        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), "Dinner", amount, Alice, [new ExpenseSplit(Alice, amount)]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Constructor_AcceptsTheLargestSupportedAmount()
    {
        var expense = new Expense(
            Guid.NewGuid(),
            "Villa",
            Expense.MaximumAmount,
            Alice,
            [new ExpenseSplit(Alice, Expense.MaximumAmount)]);

        Assert.Equal(999_999_999.99m, expense.Amount);
    }

    [Fact]
    public void Constructor_RejectsTheFirstCentAboveTheLargestSupportedAmount()
    {
        var overTheLimit = Expense.MaximumAmount + 0.01m;

        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), "Villa", overTheLimit, Alice, [new ExpenseSplit(Alice, overTheLimit)]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Constructor_RefusesAnAmountThatWouldOverflowTheCentConversionInsteadOfThrowingOverflow()
    {
        // Converting to cents multiplies by 100, so anything past long.MaxValue / 100 used to blow
        // up with an OverflowException, which the API reports as a 500 rather than a bad request.
        var pastTheCentConversion = (decimal)long.MaxValue / 100m + 1m;

        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(
                Guid.NewGuid(),
                "Villa",
                pastTheCentConversion,
                Alice,
                [new ExpenseSplit(Alice, pastTheCentConversion)]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void SplitEqually_AcceptsTheLargestSupportedAmount()
    {
        var expense = Expense.SplitEqually("Villa", Expense.MaximumAmount, Alice, [Alice, Bob, Carol]);

        Assert.Equal(Expense.MaximumAmount, expense.Splits.Sum(split => split.Share));
    }

    [Fact]
    public void SplitEqually_RejectsTheFirstCentAboveTheLargestSupportedAmount()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitEqually("Villa", Expense.MaximumAmount + 0.01m, Alice, [Alice, Bob, Carol]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void SplitEqually_RefusesAnAmountThatWouldOverflowTheCentConversionInsteadOfThrowingOverflow()
    {
        // This is the exact input that used to escape as an unhandled OverflowException.
        var pastTheCentConversion = (decimal)long.MaxValue / 100m + 1m;

        var exception = Assert.Throws<ArgumentException>(
            () => Expense.SplitEqually("Villa", pastTheCentConversion, Alice, [Alice, Bob, Carol]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Constructor_RejectsASubCentAmount()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), "Dinner", 10.005m, Alice, [new ExpenseSplit(Alice, 10.005m)]));

        Assert.Equal("amount", exception.ParamName);
    }

    [Fact]
    public void Constructor_AcceptsADescriptionExactlyAtTheLengthLimit()
    {
        var description = new string('a', Expense.MaximumDescriptionLength);

        var expense = new Expense(Guid.NewGuid(), description, 90m, Alice, [new ExpenseSplit(Alice, 90m)]);

        Assert.Equal(500, expense.Description.Length);
    }

    [Fact]
    public void Constructor_RejectsADescriptionOneCharacterOverTheLengthLimit()
    {
        var description = new string('a', Expense.MaximumDescriptionLength + 1);

        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), description, 90m, Alice, [new ExpenseSplit(Alice, 90m)]));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Constructor_MeasuresTheDescriptionLengthAfterTrimming()
    {
        // The trimmed description is what gets stored, so it is what the limit applies to.
        var padded = $"  {new string('a', Expense.MaximumDescriptionLength)}  ";

        var expense = new Expense(Guid.NewGuid(), padded, 90m, Alice, [new ExpenseSplit(Alice, 90m)]);

        Assert.Equal(Expense.MaximumDescriptionLength, expense.Description.Length);
    }

    [Fact]
    public void Constructor_RejectsAnEmptyPayer()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), "Dinner", 90m, Guid.Empty, [new ExpenseSplit(Alice, 90m)]));

        Assert.Equal("paidByMemberId", exception.ParamName);
    }

    [Fact]
    public void Constructor_RejectsAnExpenseWithoutSplits()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Expense(Guid.NewGuid(), "Dinner", 90m, Alice, []));

        Assert.Equal("splits", exception.ParamName);
    }

    [Fact]
    public void Constructor_TrimsTheDescription()
    {
        var expense = new Expense(Guid.NewGuid(), "  Dinner  ", 90m, Alice, [new ExpenseSplit(Alice, 90m)]);

        Assert.Equal("Dinner", expense.Description);
    }

    [Fact]
    public void Splits_AreNotAffectedByMutatingTheSourceCollection()
    {
        var splits = new List<ExpenseSplit> { new(Alice, 90m) };
        var expense = new Expense(Guid.NewGuid(), "Dinner", 90m, Alice, splits);

        splits.Add(new ExpenseSplit(Bob, 10m));

        Assert.Single(expense.Splits);
    }
}
