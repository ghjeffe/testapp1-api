using LocalHelloApp.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

builder.Services.AddDbContext<GreetingDbContext>(options =>
    options.UseSqlServer(DatabaseConnection.Build(builder.Configuration)));

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<GreetingDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseCors();

app.MapGet("/api/greeting", async (
    string? name,
    GreetingDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var displayName = string.IsNullOrWhiteSpace(name) ? "friend" : name.Trim();
    if (displayName.Length > 255)
    {
        return Results.BadRequest(new { error = "The name must be 255 characters or fewer." });
    }

    var user = await dbContext.Users
        .SingleOrDefaultAsync(user => user.Username == displayName, cancellationToken);
    var greeting = user?.Greeting ?? $"Hello, {displayName}!";
    return Results.Ok(new GreetingResponse(greeting));
});

app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/readyz", async (
    GreetingDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var isDatabaseAvailable = await dbContext.Database.CanConnectAsync(cancellationToken);
    return isDatabaseAvailable
        ? Results.Ok(new { status = "ready" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
});

app.Run();

record GreetingResponse(string Message);
