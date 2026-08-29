using ExpenseSplitter.Domain;

namespace ExpenseSplitter.Api.Errors;

/// <summary>
/// Turns the domain's complaints into field-level validation errors.
/// </summary>
/// <remarks>
/// The domain is the authority on its own invariants, so the API asks it rather than re-checking
/// the same rules beforehand. Two copies of a rule drift apart; one of them then lets through what
/// the other rejects. What the API adds is the link back to the request field, which the domain
/// has no notion of: <see cref="ArgumentException.ParamName"/> names a constructor parameter, and
/// this maps it onto the JSON field the client actually sent.
/// </remarks>
internal static class DomainErrors
{
    /// <summary>The validation key used when no request field can be singled out.</summary>
    private const string GeneralKey = "";

    /// <summary>
    /// Tells whether an exception is the domain refusing input, as opposed to a genuine fault.
    /// </summary>
    public static bool IsRejection(Exception exception) =>
        exception is ArgumentException or InvalidSplitException;

    /// <summary>
    /// Describes a domain rejection as validation errors, under the given request field.
    /// </summary>
    /// <param name="exception">The rejection to describe.</param>
    /// <param name="field">The request field to blame, or <see langword="null"/> to derive it.</param>
    public static Dictionary<string, string[]> ToValidationErrors(Exception exception, string? field = null) =>
        new() { [field ?? FieldFor(exception)] = [Describe(exception)] };

    /// <summary>
    /// Reports a rejection in plain words, without the parameter name .NET appends.
    /// </summary>
    public static string Describe(Exception exception)
    {
        var message = exception.Message;
        var appended = message.IndexOf(" (Parameter '", StringComparison.Ordinal);

        return appended < 0 ? message : message[..appended];
    }

    /// <summary>
    /// Maps the constructor parameter the domain blamed onto the request field that carried it.
    /// </summary>
    private static string FieldFor(Exception exception) => exception switch
    {
        InvalidSplitException => "customSplits",
        ArgumentException { ParamName: "splits" or "participantIds" } => "customSplits",
        ArgumentException { ParamName: "amount" } => "amount",
        ArgumentException { ParamName: "description" } => "description",
        ArgumentException { ParamName: "paidByMemberId" } => "paidByMemberId",
        ArgumentException { ParamName: "name" } => "name",
        ArgumentException { ParamName: "members" } => "memberNames",
        _ => GeneralKey,
    };
}
