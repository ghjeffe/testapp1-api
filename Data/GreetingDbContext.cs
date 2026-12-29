using LocalHelloApp.Models;
using Microsoft.EntityFrameworkCore;

namespace LocalHelloApp.Data;

public sealed class GreetingDbContext(DbContextOptions<GreetingDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<User>();
        user.ToTable("users");
        user.HasKey(user => user.Username);
        user.Property(user => user.Username)
            .HasColumnName("username")
            .HasMaxLength(255)
            .IsRequired();
        user.Property(user => user.Greeting)
            .HasColumnName("greeting")
            .HasMaxLength(1000)
            .IsRequired();
    }
}
