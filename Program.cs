var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

app.MapGet("/api/greeting", (string? name) =>
{
    var displayName = string.IsNullOrWhiteSpace(name) ? "friend" : name.Trim();
    return Results.Ok(new GreetingResponse($"Hello, {displayName}!"));
});

app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }));

app.Run();

record GreetingResponse(string Message);
