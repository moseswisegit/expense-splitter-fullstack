namespace ExpenseSplitter.Domain;

/// <summary>
/// A person taking part in a group's shared expenses.
/// </summary>
public sealed class Member
{
    /// <summary>
    /// The longest a member name may be, matching the column width declared for it in storage.
    /// </summary>
    /// <remarks>
    /// The width was declared on the column but never enforced: SQLite ignores a length constraint,
    /// so a name of any size was accepted and stored. Enforcing it here rather than in the API keeps
    /// the rule where the other name rules already live, and applies it to every caller.
    /// </remarks>
    public const int MaximumNameLength = 200;

    /// <summary>
    /// Creates a member with an explicit identity, typically when rehydrating from storage.
    /// </summary>
    /// <param name="id">The member identifier. Must not be <see cref="Guid.Empty"/>.</param>
    /// <param name="name">The display name. Must not be blank; surrounding whitespace is trimmed.</param>
    /// <exception cref="ArgumentException">The identifier is empty or the name is blank.</exception>
    public Member(Guid id, string name)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A member identifier cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A member name cannot be blank.", nameof(name));
        }

        var trimmed = name.Trim();

        if (trimmed.Length > MaximumNameLength)
        {
            throw new ArgumentException(
                $"A member name cannot exceed {MaximumNameLength} characters.",
                nameof(name));
        }

        Id = id;
        Name = trimmed;
    }

    /// <summary>The member identifier.</summary>
    public Guid Id { get; }

    /// <summary>The member display name.</summary>
    public string Name { get; }

    /// <summary>
    /// Creates a brand new member with a freshly generated identifier.
    /// </summary>
    /// <param name="name">The display name. Must not be blank.</param>
    /// <returns>The new member.</returns>
    /// <exception cref="ArgumentException">The name is blank.</exception>
    public static Member Create(string name) => new(Guid.NewGuid(), name);
}
