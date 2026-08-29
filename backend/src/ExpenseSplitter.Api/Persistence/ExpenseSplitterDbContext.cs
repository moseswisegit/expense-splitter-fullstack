using Microsoft.EntityFrameworkCore;

namespace ExpenseSplitter.Api.Persistence;

/// <summary>
/// The SQLite store behind the API.
/// </summary>
/// <param name="options">The context options, supplied by dependency injection.</param>
public sealed class ExpenseSplitterDbContext(DbContextOptions<ExpenseSplitterDbContext> options)
    : DbContext(options)
{
    /// <summary>The stored groups.</summary>
    public DbSet<GroupRecord> Groups => Set<GroupRecord>();

    /// <summary>The stored expenses.</summary>
    public DbSet<ExpenseRecord> Expenses => Set<ExpenseRecord>();

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every decimal in this model is money and every instant is a creation date, so both
        // conversions are applied model-wide rather than repeated on each property.
        configurationBuilder.Properties<decimal>().HaveConversion<MoneyToCentsConverter>();
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Identifiers are minted by the domain, never by the store. Saying so matters beyond
        // documentation: left to its default, EF Core treats a Guid key as store-generated and
        // then reads an already-set key on an untracked entity as "this row exists". Adding a
        // member to a loaded group would be sent as an UPDATE against a row that was never
        // inserted, which fails as a phantom concurrency conflict.
        modelBuilder.Entity<GroupRecord>().Property(record => record.Id).ValueGeneratedNever();
        modelBuilder.Entity<MemberRecord>().Property(record => record.Id).ValueGeneratedNever();
        modelBuilder.Entity<ExpenseRecord>().Property(record => record.Id).ValueGeneratedNever();

        modelBuilder.Entity<GroupRecord>(group =>
        {
            group.ToTable("Groups");
            group.HasKey(record => record.Id);
            group.Property(record => record.Name).IsRequired().HasMaxLength(200);

            group.HasMany(record => record.Members)
                .WithOne()
                .HasForeignKey(member => member.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            group.HasMany(record => record.Expenses)
                .WithOne()
                .HasForeignKey(expense => expense.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MemberRecord>(member =>
        {
            member.ToTable("Members");
            member.HasKey(record => record.Id);
            member.Property(record => record.Name).IsRequired().HasMaxLength(200);
            member.HasIndex(record => new { record.GroupId, record.Position }).IsUnique();
        });

        modelBuilder.Entity<ExpenseRecord>(expense =>
        {
            expense.ToTable("Expenses");
            expense.HasKey(record => record.Id);
            expense.Property(record => record.Description).IsRequired().HasMaxLength(500);
            expense.HasIndex(record => new { record.GroupId, record.CreatedAt });

            expense.HasMany(record => record.Splits)
                .WithOne()
                .HasForeignKey(split => split.ExpenseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExpenseSplitRecord>(split =>
        {
            split.ToTable("ExpenseSplits");
            // A member holds at most one share of a given expense, which the composite key enforces.
            split.HasKey(record => new { record.ExpenseId, record.MemberId });
        });
    }
}
