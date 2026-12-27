using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using YuviAI.Infrastructure.Persistence;

namespace YuviAI.Tests.Integration;

public sealed class YuviAiWebAppFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly SqliteConnection _connection;

    public const string TestJwtSecret = "YuviAI_Integration_Test_Secret_Key_At_Least_32_Bytes_Long_2026!";
    public const string AllowedOrigin = "http://localhost:5173";

    public YuviAiWebAppFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=unused_in_tests;User=u;Password=p;");
        builder.UseSetting("Database:AutoMigrate", "false");
        builder.UseSetting("Jwt:Issuer", "YuviAI.Api");
        builder.UseSetting("Jwt:Audience", "YuviAI.Client");
        builder.UseSetting("Jwt:SecretKey", TestJwtSecret);
        builder.UseSetting("Jwt:AccessTokenMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");
        builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin);
        builder.UseSetting("Gemini:UseMockWhenKeyMissing", "true");
        builder.UseSetting("Gemini:ApiKey", "");
        builder.UseSetting("AdminSeed:Email", "admin@yuviai.test");
        builder.UseSetting("AdminSeed:Password", "AdminPass1!");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
        DbSeeder.SeedAsync(host.Services, runMigrations: false).GetAwaiter().GetResult();

        return host;
    }

    public new void Dispose()
    {
        base.Dispose();
        _connection.Dispose();
    }
}
