var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/greeting", (string? name) =>
{
    var displayName = string.IsNullOrWhiteSpace(name) ? "friend" : name.Trim();
    return Results.Ok(new GreetingResponse($"Hello, {displayName}!"));
});

app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }));

app.Run();

record GreetingResponse(string Message);
