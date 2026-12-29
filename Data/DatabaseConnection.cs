using Microsoft.Data.SqlClient;

namespace LocalHelloApp.Data;

public static class DatabaseConnection
{
    public static string Build(IConfiguration configuration)
    {
        var database = configuration.GetSection("Database");
        var user = database["User"]
            ?? throw new InvalidOperationException("Database:User is required.");
        var password = database["Password"]
            ?? throw new InvalidOperationException("Database:Password is required.");

        return new SqlConnectionStringBuilder
        {
            DataSource = $"{database["Host"] ?? "localhost"},{database.GetValue<int>("Port", 1433)}",
            InitialCatalog = database["Name"] ?? "testapp1",
            UserID = user,
            Password = password,
            Encrypt = true,
            TrustServerCertificate = true,
        }.ConnectionString;
    }
}
