using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YuviAI.Application.Common.Options;
using YuviAI.Domain.Entities;

namespace YuviAI.Infrastructure.Persistence;

public static class AppRoles
{
    public const string User = "User";
    public const string Admin = "Admin";
}

public static class DbSeeder
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        bool runMigrations = true,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        var context = services.GetRequiredService<AppDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminOptions = services.GetRequiredService<IOptions<AdminSeedOptions>>().Value;

        if (runMigrations && context.Database.IsRelational())
        {
            await context.Database.MigrateAsync(cancellationToken);
        }

        foreach (var role in new[] { AppRoles.User, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                if (!result.Succeeded)
                {
                    logger.LogError("Failed creating role {Role}: {Errors}",
                        role, string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }

        if (string.IsNullOrWhiteSpace(adminOptions.Email) || string.IsNullOrWhiteSpace(adminOptions.Password))
        {
            logger.LogWarning("AdminSeed:Email or AdminSeed:Password not configured; skipping admin user seed.");
            return;
        }

        var existingAdmin = await userManager.FindByEmailAsync(adminOptions.Email);
        if (existingAdmin is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminOptions.Email,
                Email = adminOptions.Email,
                DisplayName = string.IsNullOrWhiteSpace(adminOptions.DisplayName)
                    ? "YuviAI Admin"
                    : adminOptions.DisplayName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(admin, adminOptions.Password);
            if (!createResult.Succeeded)
            {
                logger.LogError("Failed seeding admin user: {Errors}",
                    string.Join(", ", createResult.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRolesAsync(admin, [AppRoles.Admin, AppRoles.User]);
            logger.LogInformation("Seeded admin user {Email}.", adminOptions.Email);
        }
        else if (!await userManager.IsInRoleAsync(existingAdmin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(existingAdmin, AppRoles.Admin);
        }
    }
}
