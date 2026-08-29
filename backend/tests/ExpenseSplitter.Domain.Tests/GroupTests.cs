namespace ExpenseSplitter.Domain.Tests;

public class GroupTests
{
    [Fact]
    public void Constructor_KeepsIdNameAndMembers()
    {
        var id = Guid.NewGuid();
        var alice = Member.Create("Alice");
        var bob = Member.Create("Bob");

        var group = new Group(id, "Trip to Lisbon", [alice, bob]);

        Assert.Equal(id, group.Id);
        Assert.Equal("Trip to Lisbon", group.Name);
        Assert.Equal([alice, bob], group.Members);
    }

    [Fact]
    public void Constructor_RejectsEmptyId()
    {
        var exception = Assert.Throws<ArgumentException>(() => new Group(Guid.Empty, "Trip", []));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string? name)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Group(Guid.NewGuid(), name!, []));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Constructor_AcceptsANameExactlyAtTheLengthLimit()
    {
        var name = new string('a', Group.MaximumNameLength);

        var group = new Group(Guid.NewGuid(), name, []);

        Assert.Equal(200, group.Name.Length);
    }

    [Fact]
    public void Constructor_RejectsANameOneCharacterOverTheLengthLimit()
    {
        var name = new string('a', Group.MaximumNameLength + 1);

        var exception = Assert.Throws<ArgumentException>(() => new Group(Guid.NewGuid(), name, []));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Constructor_RejectsDuplicateMembers()
    {
        var alice = Member.Create("Alice");
        var alsoAlice = new Member(alice.Id, "Alice (duplicate)");

        var exception = Assert.Throws<ArgumentException>(
            () => new Group(Guid.NewGuid(), "Trip", [alice, alsoAlice]));

        Assert.Equal("members", exception.ParamName);
    }

    [Fact]
    public void Constructor_RejectsTwoMembersSharingAName()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Group(Guid.NewGuid(), "Trip", [Member.Create("Alice"), Member.Create("Alice")]));

        Assert.Equal("members", exception.ParamName);
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("ALICE")]
    [InlineData("AlIcE")]
    [InlineData("  Alice  ")]
    public void Constructor_RejectsTwoMembersWhoseNamesOnlyDifferByCaseOrPadding(string secondName)
    {
        var exception = Assert.Throws<ArgumentException>(
            () => new Group(Guid.NewGuid(), "Trip", [Member.Create("Alice"), Member.Create(secondName)]));

        Assert.Equal("members", exception.ParamName);
    }

    [Fact]
    public void Constructor_AcceptsNamesThatDifferByMoreThanCase()
    {
        var group = new Group(Guid.NewGuid(), "Trip", [Member.Create("Jose"), Member.Create("José")]);

        Assert.Equal(2, group.Members.Count);
    }

    [Fact]
    public void AddMember_RejectsANameAlreadyInTheGroup()
    {
        var group = Group.Create("Trip", Member.Create("Alice"));

        var exception = Assert.Throws<ArgumentException>(() => group.AddMember(Member.Create("Alice")));

        Assert.Equal("member", exception.ParamName);
        Assert.Single(group.Members);
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("ALICE")]
    public void AddMember_RejectsANameThatOnlyDiffersByCase(string name)
    {
        var group = Group.Create("Trip", Member.Create("Alice"));

        var exception = Assert.Throws<ArgumentException>(() => group.AddMember(Member.Create(name)));

        Assert.Equal("member", exception.ParamName);
    }

    [Fact]
    public void AddMember_AcceptsADistinctName()
    {
        var group = Group.Create("Trip", Member.Create("Alice"));

        group.AddMember(Member.Create("Bob"));

        Assert.Equal(2, group.Members.Count);
    }

    [Fact]
    public void Constructor_CopiesTheSourceCollection()
    {
        var members = new List<Member> { Member.Create("Alice") };
        var group = new Group(Guid.NewGuid(), "Trip", members);

        members.Add(Member.Create("Bob"));

        Assert.Single(group.Members);
    }

    [Fact]
    public void AddMember_AppendsTheMember()
    {
        var group = Group.Create("Trip");
        var alice = Member.Create("Alice");

        group.AddMember(alice);

        Assert.Equal([alice], group.Members);
    }

    [Fact]
    public void AddMember_RejectsAnAlreadyRegisteredId()
    {
        var alice = Member.Create("Alice");
        var group = Group.Create("Trip", alice);

        var exception = Assert.Throws<ArgumentException>(
            () => group.AddMember(new Member(alice.Id, "Alice again")));

        Assert.Equal("member", exception.ParamName);
    }

    [Fact]
    public void Create_StartsWithTheProvidedMembers()
    {
        var alice = Member.Create("Alice");

        var group = Group.Create("Trip", alice);

        Assert.NotEqual(Guid.Empty, group.Id);
        Assert.Equal([alice], group.Members);
    }
}
