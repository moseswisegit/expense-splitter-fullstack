using ExpenseSplitter.Api.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddDbContext<ExpenseSplitterDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("ExpenseSplitter")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ExpenseSplitterDbContext>().Database.MigrateAsync();
}

await app.RunAsync();

/// <summary>
/// Names the generated entry-point class so <c>WebApplicationFactory</c> can target it.
/// </summary>
public partial class Program;
