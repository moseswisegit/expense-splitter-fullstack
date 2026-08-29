using Microsoft.AspNetCore.Http.HttpResults;

namespace ExpenseSplitter.Api.Errors;

/// <summary>
/// The problem responses shared by several endpoints.
/// </summary>
internal static class ApiProblems
{
    /// <summary>
    /// Reports that a group does not exist, as RFC 7807 problem details.
    /// </summary>
    public static ProblemHttpResult GroupNotFound(Guid groupId) =>
        TypedResults.Problem(
            title: "Group not found.",
            detail: $"No group with identifier '{groupId}' exists.",
            statusCode: StatusCodes.Status404NotFound);
}
