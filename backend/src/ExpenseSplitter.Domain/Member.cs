namespace ExpenseSplitter.Domain;

/// <summary>
/// A person taking part in a group's shared expenses.
/// </summary>
public sealed class Member
{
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

        Id = id;
        Name = name.Trim();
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
