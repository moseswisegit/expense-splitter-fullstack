using ExpenseSplitter.Api.Endpoints;
using ExpenseSplitter.Api.Errors;
using ExpenseSplitter.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "frontend";

builder.Services.AddOpenApi();

// Turns the framework's bare status-code responses into RFC 7807 problem details, so a client
// gets the same shape whether the API refused the request or the routing layer did.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddDbContext<ExpenseSplitterDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("ExpenseSplitter")));

// Injected rather than read from DateTimeOffset.UtcNow so that tests can pin creation dates.
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddCors(options => options.AddPolicy(
    FrontendCorsPolicy,
    policy => policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// Sits inside the developer exception page, so a domain rejection is answered here even in
// development, while a genuine fault still travels out to be reported in full.
app.UseExceptionHandler();

app.UseCors(FrontendCorsPolicy);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGroupEndpoints();
app.MapExpenseEndpoints();
app.MapBalanceEndpoints();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ExpenseSplitterDbContext>().Database.MigrateAsync();
}

await app.RunAsync();

/// <summary>
/// Names the generated entry-point class so <c>WebApplicationFactory</c> can target it.
/// </summary>
public partial class Program;
