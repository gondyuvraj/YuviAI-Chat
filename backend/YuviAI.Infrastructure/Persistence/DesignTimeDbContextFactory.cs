using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace YuviAI.Infrastructure.Persistence;

// Used by EF CLI tools so migrations can run without starting the API or connecting to MySQL.
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("YUVIAI_DESIGNTIME_CONNECTION")
            ?? "Server=localhost;Port=3306;Database=yuviai_chat;User=root;Password=dev_only_placeholder;";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseMySQL(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
