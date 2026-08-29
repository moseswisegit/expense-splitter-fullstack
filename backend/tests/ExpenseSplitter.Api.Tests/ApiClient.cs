using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace ExpenseSplitter.Api.Tests;

/// <summary>
/// Drives the API over HTTP the way a client would.
/// </summary>
/// <remarks>
/// Requests are sent as anonymous objects rather than the API's own request records, so a field
/// renamed on the server shows up here as a failing test instead of being renamed on both sides at
/// once and passing regardless.
/// </remarks>
internal static class ApiClient
{
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    public static async Task<GroupDto> CreateGroupAsync(this HttpClient client, string name, params string[] memberNames)
    {
        var response = await client.PostAsJsonAsync("/api/groups", new { name, memberNames });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await response.ReadAsync<GroupDto>();
    }

    public static async Task<MemberDto> AddMemberAsync(this HttpClient client, Guid groupId, string name)
    {
        var response = await client.PostAsJsonAsync($"/api/groups/{groupId}/members", new { name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await response.ReadAsync<MemberDto>();
    }

    public static Task<HttpResponseMessage> PostEqualExpenseAsync(
        this HttpClient client,
        Guid groupId,
        string description,
        string amount,
        Guid paidByMemberId) =>
        client.PostAsJsonAsync(
            $"/api/groups/{groupId}/expenses",
            new { description, amount, paidByMemberId, splitType = "equal" });

    public static Task<HttpResponseMessage> PostCustomExpenseAsync(
        this HttpClient client,
        Guid groupId,
        string description,
        string amount,
        Guid paidByMemberId,
        params (Guid MemberId, string Share)[] splits) =>
        client.PostAsJsonAsync(
            $"/api/groups/{groupId}/expenses",
            new
            {
                description,
                amount,
                paidByMemberId,
                splitType = "custom",
                customSplits = splits.Select(split => new { memberId = split.MemberId, share = split.Share }),
            });

    public static async Task<ExpenseDto> AddEqualExpenseAsync(
        this HttpClient client,
        Guid groupId,
        string description,
        string amount,
        Guid paidByMemberId)
    {
        var response = await client.PostEqualExpenseAsync(groupId, description, amount, paidByMemberId);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await response.ReadAsync<ExpenseDto>();
    }

    public static Task<ExpenseDto[]> GetExpensesAsync(this HttpClient client, Guid groupId) =>
        client.ReadJsonAsync<ExpenseDto[]>($"/api/groups/{groupId}/expenses");

    public static Task<BalanceDto[]> GetBalancesAsync(this HttpClient client, Guid groupId) =>
        client.ReadJsonAsync<BalanceDto[]>($"/api/groups/{groupId}/balances");

    public static Task<SettlementDto[]> GetSettlementsAsync(this HttpClient client, Guid groupId) =>
        client.ReadJsonAsync<SettlementDto[]>($"/api/groups/{groupId}/settlements");

    /// <summary>Reads the validation errors of a response, failing the test if it is not a 400.</summary>
    public static async Task<IDictionary<string, string[]>> ReadValidationErrorsAsync(this HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return (await response.ReadAsync<HttpValidationProblemDetails>()).Errors;
    }

    public static Task<GroupDto> GetGroupAsync(this HttpClient client, Guid groupId) =>
        client.ReadJsonAsync<GroupDto>($"/api/groups/{groupId}");

    public static Task<GroupSummaryDto[]> ListGroupsAsync(this HttpClient client) =>
        client.ReadJsonAsync<GroupSummaryDto[]>("/api/groups");

    public static async Task<T> ReadJsonAsync<T>(this HttpClient client, string route)
    {
        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.ReadAsync<T>();
    }

    private static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(Json)
        ?? throw new InvalidOperationException($"The response body was null, expected {typeof(T).Name}.");
}
