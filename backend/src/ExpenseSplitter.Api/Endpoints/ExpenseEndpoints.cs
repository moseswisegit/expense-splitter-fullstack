using ExpenseSplitter.Api.Contracts;
using ExpenseSplitter.Api.Errors;
using ExpenseSplitter.Api.Persistence;
using ExpenseSplitter.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplitter.Api.Endpoints;

/// <summary>
/// The endpoints recording and listing the expenses of a group.
/// </summary>
public static class ExpenseEndpoints
{
    private const string EqualSplit = "equal";
    private const string CustomSplit = "custom";

    /// <summary>Maps the expense endpoints onto the application.</summary>
    public static RouteGroupBuilder MapExpenseEndpoints(this IEndpointRouteBuilder routes)
    {
        var expenses = routes.MapGroup("/api/groups/{groupId:guid}/expenses").WithTags("Expenses");

        expenses.MapGet("/", ListExpensesAsync)
            .WithSummary("Lists the expenses of a group, oldest first.");

        expenses.MapPost("/", CreateExpenseAsync)
            .WithSummary("Records an expense, split equally or over explicit shares.");

        return expenses;
    }

    private static async Task<Results<Ok<ExpenseDto[]>, ProblemHttpResult>> ListExpensesAsync(
        Guid groupId,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        if (!await database.Groups.AnyAsync(group => group.Id == groupId, cancellationToken))
        {
            return ApiProblems.GroupNotFound(groupId);
        }

        var records = await database.Expenses
            .AsNoTracking()
            .Include(expense => expense.Splits)
            .Where(expense => expense.GroupId == groupId)
            .OrderBy(expense => expense.CreatedAt)
            .ThenBy(expense => expense.Id)
            .ToArrayAsync(cancellationToken);

        return TypedResults.Ok(Array.ConvertAll(records, record => record.ToDto()));
    }

    private static async Task<Results<Created<ExpenseDto>, ValidationProblem, ProblemHttpResult>> CreateExpenseAsync(
        Guid groupId,
        CreateExpenseRequest request,
        ExpenseSplitterDbContext database,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var groupRecord = await database.Groups
            .AsNoTracking()
            .Include(group => group.Members)
            .FirstOrDefaultAsync(group => group.Id == groupId, cancellationToken);

        if (groupRecord is null)
        {
            return ApiProblems.GroupNotFound(groupId);
        }

        var memberIds = groupRecord.Members
            .OrderBy(member => member.Position)
            .Select(member => member.Id)
            .ToArray();

        // The checks the API owns are gathered rather than returned one at a time, so a malformed
        // request comes back naming every field it got wrong. The domain's own objections are
        // raised afterwards and one at a time, since it stops at the first invariant broken.
        var errors = new Dictionary<string, string[]>();

        if (!Money.TryParse(request.Amount, out var amount))
        {
            errors["amount"] = ["An amount must be a plain decimal number, such as \"33.34\"."];
        }

        var paidBy = ReadMemberId(request.PaidByMemberId, memberIds, errors, "paidByMemberId");
        var splitType = ReadSplitType(request.SplitType, memberIds, errors);
        var splits = splitType == CustomSplit
            ? ReadCustomSplits(request.CustomSplits, memberIds, errors)
            : [];

        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        Expense expense;
        try
        {
            // The domain owns the rest: a blank description, an amount that is not positive or not
            // a whole number of cents, a member split over twice, shares that miss the total.
            expense = splitType == EqualSplit
                ? Expense.SplitEqually(request.Description!, amount, paidBy, memberIds)
                : Expense.SplitExactly(request.Description!, amount, paidBy, splits);
        }
        catch (Exception exception) when (DomainErrors.IsRejection(exception))
        {
            return TypedResults.ValidationProblem(DomainErrors.ToValidationErrors(exception));
        }

        var record = expense.ToRecord(groupId, clock.GetUtcNow());
        database.Expenses.Add(record);
        await database.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/groups/{groupId}/expenses/{record.Id}", record.ToDto());
    }

    /// <summary>
    /// Reads a member identifier and checks it against the group roster.
    /// </summary>
    /// <remarks>
    /// Membership is the one rule the domain cannot apply here: an <see cref="Expense"/> knows the
    /// identifiers it names but not which group they belong to.
    /// </remarks>
    private static Guid ReadMemberId(
        string? value,
        IReadOnlyCollection<Guid> memberIds,
        Dictionary<string, string[]> errors,
        string field)
    {
        if (!Guid.TryParse(value, out var memberId))
        {
            errors[field] = ["A member identifier must be a GUID."];
            return Guid.Empty;
        }

        if (!memberIds.Contains(memberId))
        {
            errors[field] = [$"Member '{memberId}' does not belong to this group."];
        }

        return memberId;
    }

    /// <summary>
    /// Reads the requested split type, rejecting anything the API does not offer.
    /// </summary>
    private static string? ReadSplitType(
        string? value,
        IReadOnlyCollection<Guid> memberIds,
        Dictionary<string, string[]> errors)
    {
        if (string.Equals(value, EqualSplit, StringComparison.OrdinalIgnoreCase))
        {
            // Splitting equally spreads the amount over the whole group, so an empty group has
            // nobody to spread it over. Caught here because the domain would blame its own
            // participant list, which is not a field the client sent.
            if (memberIds.Count == 0)
            {
                errors["splitType"] = ["An equal split needs at least one member in the group."];
            }

            return EqualSplit;
        }

        if (string.Equals(value, CustomSplit, StringComparison.OrdinalIgnoreCase))
        {
            return CustomSplit;
        }

        errors["splitType"] = [$"A split type must be either \"{EqualSplit}\" or \"{CustomSplit}\"."];
        return null;
    }

    /// <summary>
    /// Reads the explicit shares of a custom split.
    /// </summary>
    /// <remarks>
    /// Only what the domain cannot judge is checked here: that the entries are well formed and
    /// name members of this group. Whether the shares add up to the amount is the domain's call.
    /// </remarks>
    private static List<ExpenseSplit> ReadCustomSplits(
        IReadOnlyList<CustomSplitRequest?>? requested,
        IReadOnlyCollection<Guid> memberIds,
        Dictionary<string, string[]> errors)
    {
        if (requested is null or { Count: 0 })
        {
            errors["customSplits"] = ["A custom split needs at least one share."];
            return [];
        }

        var splits = new List<ExpenseSplit>(requested.Count);

        for (var index = 0; index < requested.Count; index++)
        {
            var entry = requested[index];

            if (entry is null)
            {
                errors[$"customSplits[{index}]"] = ["A share cannot be null."];
                continue;
            }

            var memberId = ReadMemberId(entry.MemberId, memberIds, errors, $"customSplits[{index}].memberId");

            if (!Money.TryParse(entry.Share, out var share))
            {
                errors[$"customSplits[{index}].share"] = ["A share must be a plain decimal number."];
                continue;
            }

            splits.Add(new ExpenseSplit(memberId, share));
        }

        return splits;
    }
}
