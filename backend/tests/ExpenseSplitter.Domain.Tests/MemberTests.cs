namespace ExpenseSplitter.Domain.Tests;

public class MemberTests
{
    [Fact]
    public void Constructor_KeepsIdAndName()
    {
        var id = Guid.NewGuid();

        var member = new Member(id, "Alice");

        Assert.Equal(id, member.Id);
        Assert.Equal("Alice", member.Name);
    }

    [Fact]
    public void Constructor_TrimsSurroundingWhitespaceFromName()
    {
        var member = new Member(Guid.NewGuid(), "  Alice  ");

        Assert.Equal("Alice", member.Name);
    }

    [Fact]
    public void Constructor_RejectsEmptyId()
    {
        var exception = Assert.Throws<ArgumentException>(() => new Member(Guid.Empty, "Alice"));

        Assert.Equal("id", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string? name)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Member(Guid.NewGuid(), name!));

        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void Create_AssignsANewNonEmptyId()
    {
        var first = Member.Create("Alice");
        var second = Member.Create("Bob");

        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotEqual(first.Id, second.Id);
    }
}
