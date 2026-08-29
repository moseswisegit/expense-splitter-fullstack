using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ExpenseSplitter.Api.Tests;

/// <summary>
/// Runs the API against a throwaway SQLite file.
/// </summary>
/// <remarks>
/// Only the connection string is overridden, so the application under test wires itself exactly as
/// it does in production, migrations included: the schema these tests run against is the one the
/// committed migration produces, not one a test helper built. A file rather than an in-memory
/// database keeps that honest without depending on a connection being held open for the store to
/// keep existing.
/// </remarks>
public sealed class ExpenseSplitterApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"expensesplitter-tests-{Guid.NewGuid():N}.db");

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:ExpenseSplitter", $"Data Source={_databasePath}");
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            File.Delete(_databasePath);
        }
    }
}
