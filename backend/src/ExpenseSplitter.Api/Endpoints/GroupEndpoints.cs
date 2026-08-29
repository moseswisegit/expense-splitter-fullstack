using ExpenseSplitter.Api.Contracts;
using ExpenseSplitter.Api.Errors;
using ExpenseSplitter.Api.Persistence;
using ExpenseSplitter.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplitter.Api.Endpoints;

/// <summary>
/// The endpoints handling groups and their membership.
/// </summary>
public static class GroupEndpoints
{
    /// <summary>Maps the group and member endpoints onto the application.</summary>
    public static RouteGroupBuilder MapGroupEndpoints(this IEndpointRouteBuilder routes)
    {
        // A non-GUID identifier fails the route constraint and never reaches a handler, which
        // answers 404 for a group that could not exist in the first place.
        var groups = routes.MapGroup("/api/groups").WithTags("Groups");

        groups.MapPost("/", CreateGroupAsync)
            .WithSummary("Creates a group and its founding members.");

        groups.MapGet("/", ListGroupsAsync)
            .WithSummary("Lists every group, oldest first.");

        groups.MapGet("/{groupId:guid}", GetGroupAsync)
            .WithSummary("Returns a group and its members.");

        groups.MapPost("/{groupId:guid}/members", AddMemberAsync)
            .WithSummary("Adds a member to a group.");

        return groups;
    }

    private static async Task<Results<Created<GroupDto>, ValidationProblem>> CreateGroupAsync(
        CreateGroupRequest request,
        ExpenseSplitterDbContext database,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        // Members and the group are built in separate steps: both report a blank name through the
        // parameter "name", so only the step that failed can say which field the client should fix.
        List<Member> members;
        try
        {
            members = [.. (request.MemberNames ?? []).Select(name => Member.Create(name!))];
        }
        catch (ArgumentException exception)
        {
            return TypedResults.ValidationProblem(
                DomainErrors.ToValidationErrors(exception, field: "memberNames"));
        }

        Group group;
        try
        {
            group = Group.Create(request.Name!, [.. members]);
        }
        catch (ArgumentException exception)
        {
            // The field is derived rather than forced: by this point a blank member name has already
            // been caught above, so "name" can only be the group's, while a rule about the roster as
            // a whole — two members sharing a name — belongs to memberNames.
            return TypedResults.ValidationProblem(DomainErrors.ToValidationErrors(exception));
        }

        var record = group.ToRecord(clock.GetUtcNow());
        database.Groups.Add(record);
        await database.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/groups/{record.Id}", record.ToDto());
    }

    private static async Task<Ok<GroupSummaryDto[]>> ListGroupsAsync(
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(
            await database.Groups
                .AsNoTracking()
                .OrderBy(group => group.CreatedAt)
                .ThenBy(group => group.Id)
                .Select(group => new GroupSummaryDto(group.Id, group.Name, group.Members.Count, group.CreatedAt))
                .ToArrayAsync(cancellationToken));

    private static async Task<Results<Ok<GroupDto>, ProblemHttpResult>> GetGroupAsync(
        Guid groupId,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        var record = await database.Groups
            .AsNoTracking()
            .Include(group => group.Members)
            .FirstOrDefaultAsync(group => group.Id == groupId, cancellationToken);

        return record is null
            ? ApiProblems.GroupNotFound(groupId)
            : TypedResults.Ok(record.ToDto());
    }

    private static async Task<Results<Created<MemberDto>, ValidationProblem, ProblemHttpResult>> AddMemberAsync(
        Guid groupId,
        AddMemberRequest request,
        ExpenseSplitterDbContext database,
        CancellationToken cancellationToken)
    {
        var record = await database.Groups
            .Include(group => group.Members)
            .FirstOrDefaultAsync(group => group.Id == groupId, cancellationToken);

        if (record is null)
        {
            return ApiProblems.GroupNotFound(groupId);
        }

        Member member;
        try
        {
            member = Member.Create(request.Name!);

            // The record is written directly below, but the join still goes through the domain
            // group: that is what holds the rules about who may join — no repeated identifier, no
            // repeated name — and skipping it would let this endpoint accept what creating the same
            // group in one call would refuse. The rebuilt group is only a checkpoint, so it is
            // discarded once it has had its say.
            record.ToDomain().AddMember(member);
        }
        catch (ArgumentException exception)
        {
            return TypedResults.ValidationProblem(DomainErrors.ToValidationErrors(exception, field: "name"));
        }

        // The new member joins last, so the rank continues past the highest one in use.
        var position = record.Members.Count == 0 ? 0 : record.Members.Max(existing => existing.Position) + 1;
        var memberRecord = member.ToRecord(record.Id, position);

        record.Members.Add(memberRecord);
        await database.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/groups/{record.Id}/members/{memberRecord.Id}", memberRecord.ToDto());
    }
}
