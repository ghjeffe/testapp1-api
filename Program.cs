using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];
var database = builder.Configuration.GetSection("Database");
var databaseUser = database["User"]
    ?? throw new InvalidOperationException("Database:User is required.");
var databasePassword = database["Password"]
    ?? throw new InvalidOperationException("Database:Password is required.");
var connectionString = new MySqlConnectionStringBuilder
{
    Server = database["Host"] ?? "localhost",
    Port = database.GetValue<uint>("Port", 3306),
    Database = database["Name"] ?? "testapp1",
    UserID = databaseUser,
    Password = databasePassword,
}.ConnectionString;

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

var app = builder.Build();

app.UseCors();

app.MapGet("/api/greeting", async (string? name, CancellationToken cancellationToken) =>
{
    var displayName = string.IsNullOrWhiteSpace(name) ? "friend" : name.Trim();
    if (displayName.Length > 255)
    {
        return Results.BadRequest(new { error = "The name must be 255 characters or fewer." });
    }

    await using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);
    await using var command = new MySqlCommand(
        "SELECT greeting FROM users WHERE username = @username",
        connection);
    command.Parameters.AddWithValue("@username", displayName);

    var savedGreeting = await command.ExecuteScalarAsync(cancellationToken);
    var greeting = savedGreeting as string ?? $"Hello, {displayName}!";
    return Results.Ok(new GreetingResponse(greeting));
});

app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }));

app.MapGet("/readyz", async (CancellationToken cancellationToken) =>
{
    await using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync(cancellationToken);
    await using var command = new MySqlCommand("SELECT 1", connection);
    await command.ExecuteScalarAsync(cancellationToken);
    return Results.Ok(new { status = "ready" });
});

app.Run();

record GreetingResponse(string Message);
