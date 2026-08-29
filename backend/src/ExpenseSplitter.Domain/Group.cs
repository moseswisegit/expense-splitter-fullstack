namespace ExpenseSplitter.Domain;

/// <summary>
/// A set of members who share expenses together.
/// </summary>
/// <remarks>
/// A group owns its member list: the collection handed to the constructor is copied, and
/// membership can only be changed through <see cref="AddMember"/>, which keeps identifiers unique.
/// </remarks>
public sealed class Group
{
    /// <summary>
    /// The longest a group name may be, matching the column width declared for it in storage.
    /// </summary>
    /// <remarks>
    /// The width was declared on the column but never enforced: SQLite ignores a length constraint,
    /// so a name of any size was accepted and stored.
    /// </remarks>
    public const int MaximumNameLength = 200;

    private readonly List<Member> _members;

    /// <summary>
    /// Creates a group with an explicit identity, typically when rehydrating from storage.
    /// </summary>
    /// <param name="id">The group identifier. Must not be <see cref="Guid.Empty"/>.</param>
    /// <param name="name">The group name. Must not be blank; surrounding whitespace is trimmed.</param>
    /// <param name="members">The initial members. May be empty, but must not contain duplicate identifiers.</param>
    /// <exception cref="ArgumentNullException"><paramref name="members"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// The identifier is empty, the name is blank, or two members share the same identifier.
    /// </exception>
    public Group(Guid id, string name, IEnumerable<Member> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        if (id == Guid.Empty)
        {
            throw new ArgumentException("A group identifier cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A group name cannot be blank.", nameof(name));
        }

        var trimmed = name.Trim();

        if (trimmed.Length > MaximumNameLength)
        {
            throw new ArgumentException(
                $"A group name cannot exceed {MaximumNameLength} characters.",
                nameof(name));
        }

        _members = [.. members];

        if (_members.Select(member => member.Id).Distinct().Count() != _members.Count)
        {
            throw new ArgumentException("A group cannot contain the same member twice.", nameof(members));
        }

        Id = id;
        Name = trimmed;
    }

    /// <summary>The group identifier.</summary>
    public Guid Id { get; }

    /// <summary>The group name.</summary>
    public string Name { get; }

    /// <summary>The members of the group, in the order they joined.</summary>
    public IReadOnlyList<Member> Members => _members;

    /// <summary>
    /// Creates a brand new group with a freshly generated identifier.
    /// </summary>
    /// <param name="name">The group name. Must not be blank.</param>
    /// <param name="members">The initial members. Must not contain duplicate identifiers.</param>
    /// <returns>The new group.</returns>
    /// <exception cref="ArgumentException">The name is blank or two members share the same identifier.</exception>
    public static Group Create(string name, params Member[] members) => new(Guid.NewGuid(), name, members);

    /// <summary>
    /// Adds a member to the group.
    /// </summary>
    /// <param name="member">The member to add.</param>
    /// <exception cref="ArgumentNullException"><paramref name="member"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">A member with the same identifier already belongs to the group.</exception>
    public void AddMember(Member member)
    {
        ArgumentNullException.ThrowIfNull(member);

        if (_members.Any(existing => existing.Id == member.Id))
        {
            throw new ArgumentException(
                $"Member '{member.Id}' already belongs to this group.",
                nameof(member));
        }

        _members.Add(member);
    }
}
