using ExpenseSplitter.Api.Contracts;
using ExpenseSplitter.Api.Errors;
using ExpenseSplitter.Api.Persistence;
using ExpenseSplitter.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplitter.Api.Endpoints;

/// <summary>
/// The endpoints reporting where a group stands and how to square it up.
/// </summary>
public static class BalanceEndpoints
{
    /// <summary>Maps the balance and settlement endpoints onto the application.</summary>
    public static RouteGroupBuilder MapBalanceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/groups/{groupId:guid}").WithTags("Balances");

        group.MapGet("/balances", GetBalancesAsync)
            .WithSummary("Reports what each member is owed or owes.");

        group.MapGet("/settlements", GetSettlementsAsync)
            .WithSummary("Reports the payments that bring every balance back to zero.");

        return group;
    }

    private static async Task<Results<Ok<BalanceDto[]>, ProblemHttpResult>> GetBalancesAsync(
        Guid groupId,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        var state = await LoadAsync(groupId, database, cancellationToken);

        if (state is null)
        {
            return ApiProblems.GroupNotFound(groupId);
        }

        var (group, expenses, memberNames) = state.Value;

        // The group overload is the one this endpoint wants: a member who took part in nothing is
        // reported at zero rather than left out, which is what a screen showing the whole group needs.
        var balances = BalanceCalculator.Calculate(group, expenses);

        return TypedResults.Ok(balances.Select(balance => balance.ToDto(memberNames)).ToArray());
    }

    private static async Task<Results<Ok<SettlementDto[]>, ProblemHttpResult>> GetSettlementsAsync(
        Guid groupId,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        var state = await LoadAsync(groupId, database, cancellationToken);

        if (state is null)
        {
            return ApiProblems.GroupNotFound(groupId);
        }

        var (group, expenses, memberNames) = state.Value;

        // Simplify refuses balances that do not cancel out. The group overload guarantees they do:
        // each expense credits its payer with exactly what it debits from the shares, and anyone
        // named by an expense without belonging to the group is still reported rather than dropped.
        var settlements = DebtSimplifier.Simplify(BalanceCalculator.Calculate(group, expenses));

        return TypedResults.Ok(settlements.Select(settlement => settlement.ToDto(memberNames)).ToArray());
    }

    /// <summary>
    /// Loads a group and its expenses back into the domain, along with the member names to display.
    /// </summary>
    /// <returns>The loaded state, or <see langword="null"/> when the group does not exist.</returns>
    private static async Task<(Group Group, Expense[] Expenses, Dictionary<Guid, string> MemberNames)?> LoadAsync(
        Guid groupId,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        var groupRecord = await database.Groups
            .AsNoTracking()
            .Include(group => group.Members)
            .FirstOrDefaultAsync(group => group.Id == groupId, cancellationToken);

        if (groupRecord is null)
        {
            return null;
        }

        var expenseRecords = await database.Expenses
            .AsNoTracking()
            .Include(expense => expense.Splits)
            .Where(expense => expense.GroupId == groupId)
            .OrderBy(expense => expense.CreatedAt)
            .ThenBy(expense => expense.Id)
            .ToArrayAsync(cancellationToken);

        return (
            groupRecord.ToDomain(),
            Array.ConvertAll(expenseRecords, record => record.ToDomain()),
            groupRecord.Members.ToDictionary(member => member.Id, member => member.Name));
    }
}
