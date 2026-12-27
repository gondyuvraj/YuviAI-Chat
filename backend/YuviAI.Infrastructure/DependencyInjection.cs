using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using YuviAI.Application.Abstractions;
using YuviAI.Application.Common.Options;
using YuviAI.Domain.Entities;
using YuviAI.Infrastructure.AI;
using YuviAI.Infrastructure.Identity;
using YuviAI.Infrastructure.Persistence;
using YuviAI.Infrastructure.Services;
using YuviAI.Infrastructure.Storage;

namespace YuviAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<GeminiOptions>(configuration.GetSection(GeminiOptions.SectionName));
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));
        services.Configure<CorsOptions>(configuration.GetSection(CorsOptions.SectionName));
        services.Configure<UploadOptions>(configuration.GetSection(UploadOptions.SectionName));

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection is required. Configure it via user-secrets or environment variables.");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseMySQL(connectionString));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IChatStreamingService, ChatStreamingService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IFeedbackService, FeedbackService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddSingleton<IContextWindowBuilder, ContextWindowBuilder>();

        services.AddHttpClient<GeminiProvider>();
        services.AddSingleton<MockAiProvider>();
        services.AddScoped<IAiProvider>(sp =>
        {
            var geminiOptions = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
            if (string.IsNullOrWhiteSpace(geminiOptions.ApiKey) && geminiOptions.UseMockWhenKeyMissing)
            {
                return sp.GetRequiredService<MockAiProvider>();
            }

            return sp.GetRequiredService<GeminiProvider>();
        });

        return services;
    }
}
