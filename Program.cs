using LocalHelloApp.Data;
using LocalHelloApp.Models;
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
builder.Services.AddOpenApi();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<GreetingDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/openapi/v1.json", "Greeting API v1"));
}

app.MapGet("/api/greeting", async (
    string? name,
    GreetingDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var displayName = string.IsNullOrWhiteSpace(name) ? "friend" : name.Trim();
    if (displayName.Length > 255)
    {
        return Results.BadRequest(
            new GreetingErrorResponse("The name must be 255 characters or fewer."));
    }

    var user = await dbContext.Users
        .SingleOrDefaultAsync(user => user.Username == displayName, cancellationToken);
    var greeting = user?.Greeting ?? $"Hello, {displayName}!";
    return Results.Ok(new GreetingResponse(greeting));
})
    .WithName("GetGreeting")
    .WithSummary("Get a greeting")
    .WithDescription("Accepts an optional name. Missing or blank names use 'friend'; other names are trimmed. Names longer than 255 characters return 400. A saved greeting for the trimmed name takes precedence over the default greeting.")
    .Produces<GreetingResponse>(StatusCodes.Status200OK)
    .Produces<GreetingErrorResponse>(StatusCodes.Status400BadRequest);

app.MapGet("/healthz", () => Results.Ok(new ServiceStatusResponse("healthy")))
    .WithName("GetHealth")
    .WithSummary("Check application health")
    .Produces<ServiceStatusResponse>(StatusCodes.Status200OK);

app.MapGet("/readyz", async (
    GreetingDbContext dbContext,
    CancellationToken cancellationToken) =>
{
    var isDatabaseAvailable = await dbContext.Database.CanConnectAsync(cancellationToken);
    return isDatabaseAvailable
        ? Results.Ok(new ServiceStatusResponse("ready"))
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
})
    .WithName("GetReadiness")
    .WithSummary("Check application readiness")
    .WithDescription("Returns ready when the database connection succeeds; otherwise returns 503.")
    .Produces<ServiceStatusResponse>(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status503ServiceUnavailable);

app.Run();
