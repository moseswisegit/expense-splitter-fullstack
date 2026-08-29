using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplitter.Api.Tests;

/// <summary>
/// Checks that a refused request comes back as a problem the client can act on, naming the field
/// at fault, rather than as a server error.
/// </summary>
public class ValidationTests(ExpenseSplitterApiFactory factory) : IClassFixture<ExpenseSplitterApiFactory>
{
    [Fact]
    public async Task SharesThatDoNotAddUpToTheAmountAreRefusedWithTheDifference()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Mismatch", "Alice", "Bob");
        var (alice, bob) = (group.Members[0], group.Members[1]);

        var response = await client.PostCustomExpenseAsync(
            group.Id,
            "Dinner",
            "100.00",
            alice.Id,
            (alice.Id, "25.00"),
            (bob.Id, "15.00"));

        var errors = await response.ReadValidationErrorsAsync();

        // The domain refuses this, and the refusal must arrive as a 400 against the field that
        // carried the shares rather than as an unhandled 500.
        var message = Assert.Single(errors["customSplits"]);
        Assert.Contains("40.00", message);
        Assert.Contains("100.00", message);

        // Nothing was recorded, so the group is untouched.
        Assert.Empty(await client.GetExpensesAsync(group.Id));
    }

    [Fact]
    public async Task AnAmountBelowTheCentIsRefused()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Sub-cent", "Alice");

        var response = await client.PostEqualExpenseAsync(group.Id, "Odd", "10.005", group.Members[0].Id);
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("whole cents", Assert.Single(errors["amount"]));
    }

    [Theory]
    [InlineData("0.00")]
    [InlineData("-5.00")]
    public async Task AnAmountThatIsNotPositiveIsRefused(string amount)
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync($"Amount {amount}", "Alice");

        var response = await client.PostEqualExpenseAsync(group.Id, "Bad", amount, group.Members[0].Id);
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("positive", Assert.Single(errors["amount"]));
    }

    [Fact]
    public async Task AMalformedRequestIsRefusedNamingEveryFieldAtFault()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Malformed", "Alice");

        var response = await client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/expenses",
            new { description = "Dinner", amount = "abc", paidByMemberId = "not-a-guid", splitType = "sideways" });

        var errors = await response.ReadValidationErrorsAsync();

        Assert.Equal(["amount", "paidByMemberId", "splitType"], errors.Keys.Order());
    }

    [Fact]
    public async Task APayerOutsideTheGroupIsRefused()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Stranger", "Alice");

        var response = await client.PostEqualExpenseAsync(group.Id, "Dinner", "10.00", Guid.NewGuid());
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("does not belong to this group", Assert.Single(errors["paidByMemberId"]));
    }

    [Fact]
    public async Task AShareForSomeoneOutsideTheGroupIsRefused()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Stranger share", "Alice");
        var alice = group.Members[0];

        var response = await client.PostCustomExpenseAsync(
            group.Id,
            "Dinner",
            "10.00",
            alice.Id,
            (alice.Id, "5.00"),
            (Guid.NewGuid(), "5.00"));

        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("does not belong to this group", Assert.Single(errors["customSplits[1].memberId"]));
    }

    [Fact]
    public async Task ACustomSplitWithoutAnySharesIsRefused()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("No shares", "Alice");

        var response = await client.PostCustomExpenseAsync(group.Id, "Dinner", "10.00", group.Members[0].Id);
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("at least one share", Assert.Single(errors["customSplits"]));
    }

    [Fact]
    public async Task ABlankDescriptionIsRefused()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Blank", "Alice");

        var response = await client.PostEqualExpenseAsync(group.Id, "   ", "10.00", group.Members[0].Id);
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("blank", Assert.Single(errors["description"]));
    }

    [Fact]
    public async Task ABlankGroupNameIsRefusedAgainstTheNameField()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/groups", new { name = "  ", memberNames = Array.Empty<string>() });
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("group name", Assert.Single(errors["name"]));
    }

    [Fact]
    public async Task ABlankMemberNameIsRefusedAgainstTheMemberNamesField()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/groups", new { name = "Fine", memberNames = new[] { "Alice", " " } });
        var errors = await response.ReadValidationErrorsAsync();

        // Both a blank group name and a blank member name are reported by the domain through the
        // parameter "name"; only the field the client actually sent is useful to them.
        Assert.Contains("member name", Assert.Single(errors["memberNames"]));
        Assert.DoesNotContain("name", errors.Keys);
    }

    [Fact]
    public async Task ADuplicateMemberNameIsRefusedWhenCreatingAGroup()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/groups",
            new { name = "Trip", memberNames = new[] { "Alice", "alice" } });
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("same name", Assert.Single(errors["memberNames"]));
    }

    [Fact]
    public async Task ADuplicateMemberNameIsRefusedWhenAddingAMember()
    {
        var client = factory.CreateClient();
        var group = await client.CreateGroupAsync("Trip", "Alice");

        var response = await client.PostAsJsonAsync($"/api/groups/{group.Id}/members", new { name = "ALICE" });
        var errors = await response.ReadValidationErrorsAsync();

        Assert.Contains("already belongs", Assert.Single(errors["name"]));
    }

    [Theory]
    [InlineData("/api/groups/{0}")]
    [InlineData("/api/groups/{0}/expenses")]
    [InlineData("/api/groups/{0}/balances")]
    [InlineData("/api/groups/{0}/settlements")]
    public async Task AnUnknownGroupIsReportedAsProblemDetails(string route)
    {
        var client = factory.CreateClient();
        var unknown = Guid.NewGuid();

        var response = await client.GetAsync(string.Format(route, unknown));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonSerializerOptions.Web);

        Assert.Equal(404, problem!.Status);
        Assert.Contains(unknown.ToString(), problem.Detail);
    }

    [Fact]
    public async Task AddingAMemberToAnUnknownGroupIsReportedAsProblemDetails()
    {
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/groups/{Guid.NewGuid()}/members", new { name = "Alice" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
