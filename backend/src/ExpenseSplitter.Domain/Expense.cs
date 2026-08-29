namespace ExpenseSplitter.Domain;

/// <summary>
/// Money paid by one member on behalf of a set of members.
/// </summary>
/// <remarks>
/// Every monetary value is a <see cref="decimal"/> rounded to the cent: binary floating point
/// cannot represent amounts such as 0.10 exactly, and the rounding drift would show up as a few
/// cents that never settle. The shares of an expense are checked against its amount on
/// construction, so an <see cref="Expense"/> that exists is always balanced.
/// </remarks>
public sealed class Expense
{
    private readonly List<ExpenseSplit> _splits;

    /// <summary>
    /// Creates an expense with an explicit identity, typically when rehydrating from storage.
    /// </summary>
    /// <param name="id">The expense identifier. Must not be <see cref="Guid.Empty"/>.</param>
    /// <param name="description">What the money was spent on. Must not be blank; surrounding whitespace is trimmed.</param>
    /// <param name="amount">The amount paid. Must be positive and expressed in whole cents.</param>
    /// <param name="paidByMemberId">The member who advanced the money. Must not be <see cref="Guid.Empty"/>.</param>
    /// <param name="splits">
    /// How the amount is spread over the members. Must not be empty, must not name the same member
    /// twice, and every share must be a non-negative amount of whole cents.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="splits"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any of the constraints above is violated.</exception>
    /// <exception cref="InvalidSplitException">The shares do not add up to <paramref name="amount"/>.</exception>
    public Expense(Guid id, string description, decimal amount, Guid paidByMemberId, IEnumerable<ExpenseSplit> splits)
    {
        ArgumentNullException.ThrowIfNull(splits);

        if (id == Guid.Empty)
        {
            throw new ArgumentException("An expense identifier cannot be empty.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("An expense description cannot be blank.", nameof(description));
        }

        if (amount <= 0m)
        {
            throw new ArgumentException("An expense amount must be positive.", nameof(amount));
        }

        if (!IsWholeCents(amount))
        {
            throw new ArgumentException("An expense amount must be expressed in whole cents.", nameof(amount));
        }

        if (paidByMemberId == Guid.Empty)
        {
            throw new ArgumentException("The payer identifier cannot be empty.", nameof(paidByMemberId));
        }

        _splits = [.. splits];

        if (_splits.Count == 0)
        {
            throw new ArgumentException("An expense must be split over at least one member.", nameof(splits));
        }

        if (_splits.Select(split => split.MemberId).Distinct().Count() != _splits.Count)
        {
            throw new ArgumentException("An expense cannot split over the same member twice.", nameof(splits));
        }

        if (_splits.Any(split => split.Share < 0m))
        {
            throw new ArgumentException("A share cannot be negative.", nameof(splits));
        }

        if (_splits.Any(split => !IsWholeCents(split.Share)))
        {
            throw new ArgumentException("A share must be expressed in whole cents.", nameof(splits));
        }

        var total = _splits.Sum(split => split.Share);
        if (total != amount)
        {
            throw new InvalidSplitException(amount, total);
        }

        Id = id;
        Description = description.Trim();
        Amount = amount;
        PaidByMemberId = paidByMemberId;
    }

    /// <summary>The expense identifier.</summary>
    public Guid Id { get; }

    /// <summary>What the money was spent on.</summary>
    public string Description { get; }

    /// <summary>The amount paid, in whole cents.</summary>
    public decimal Amount { get; }

    /// <summary>The member who advanced the money.</summary>
    public Guid PaidByMemberId { get; }

    /// <summary>How the amount is spread over the members. The shares always add up to <see cref="Amount"/>.</summary>
    public IReadOnlyList<ExpenseSplit> Splits => _splits;

    /// <summary>
    /// Creates an expense shared evenly between the given participants.
    /// </summary>
    /// <remarks>
    /// An amount rarely divides into equal cents, so the leftover cents are handed out one by one
    /// to the first participants: 100.00 over three members yields 33.34, 33.33 and 33.33. The
    /// shares therefore add up to the amount exactly, whatever the participant count.
    /// </remarks>
    /// <param name="description">What the money was spent on.</param>
    /// <param name="amount">The amount paid. Must be positive and expressed in whole cents.</param>
    /// <param name="paidByMemberId">The member who advanced the money.</param>
    /// <param name="participantIds">The members sharing the expense. Must not be empty nor contain duplicates.</param>
    /// <returns>The new expense.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="participantIds"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any of the constraints above is violated.</exception>
    public static Expense SplitEqually(
        string description,
        decimal amount,
        Guid paidByMemberId,
        IEnumerable<Guid> participantIds)
    {
        ArgumentNullException.ThrowIfNull(participantIds);

        var participants = participantIds.ToArray();

        if (participants.Length == 0)
        {
            throw new ArgumentException("An expense needs at least one participant.", nameof(participantIds));
        }

        if (participants.Distinct().Count() != participants.Length)
        {
            throw new ArgumentException("A participant cannot be listed twice.", nameof(participantIds));
        }

        if (amount <= 0m)
        {
            throw new ArgumentException("An expense amount must be positive.", nameof(amount));
        }

        if (!IsWholeCents(amount))
        {
            throw new ArgumentException("An expense amount must be expressed in whole cents.", nameof(amount));
        }

        return new Expense(Guid.NewGuid(), description, amount, paidByMemberId, SpreadOverCents(amount, participants));
    }

    /// <summary>
    /// Creates an expense split over explicit shares.
    /// </summary>
    /// <param name="description">What the money was spent on.</param>
    /// <param name="amount">The amount paid. Must be positive and expressed in whole cents.</param>
    /// <param name="paidByMemberId">The member who advanced the money.</param>
    /// <param name="splits">The shares, which must add up to <paramref name="amount"/>.</param>
    /// <returns>The new expense.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="splits"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Any of the constraints above is violated.</exception>
    /// <exception cref="InvalidSplitException">The shares do not add up to <paramref name="amount"/>.</exception>
    public static Expense SplitExactly(
        string description,
        decimal amount,
        Guid paidByMemberId,
        IEnumerable<ExpenseSplit> splits) =>
        new(Guid.NewGuid(), description, amount, paidByMemberId, splits);

    /// <summary>
    /// Spreads an amount over participants in whole cents, giving the remainder to the first ones.
    /// </summary>
    private static IEnumerable<ExpenseSplit> SpreadOverCents(decimal amount, IReadOnlyList<Guid> participants)
    {
        var totalCents = decimal.ToInt64(amount * 100m);
        var baseCents = totalCents / participants.Count;
        var leftoverCents = totalCents - (baseCents * participants.Count);

        return participants.Select((participant, index) =>
            new ExpenseSplit(participant, (baseCents + (index < leftoverCents ? 1 : 0)) / 100m));
    }

    /// <summary>
    /// Tells whether an amount is an exact number of cents, with no sub-cent precision.
    /// </summary>
    private static bool IsWholeCents(decimal amount) => decimal.Round(amount, 2) == amount;
}
