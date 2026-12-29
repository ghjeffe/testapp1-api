using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LocalHelloApp.Data;

public sealed class GreetingDbContextFactory : IDesignTimeDbContextFactory<GreetingDbContext>
{
    public GreetingDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariables()
            .Build();
        var options = new DbContextOptionsBuilder<GreetingDbContext>()
            .UseSqlServer(DatabaseConnection.Build(configuration))
            .Options;

        return new GreetingDbContext(options);
    }
}
