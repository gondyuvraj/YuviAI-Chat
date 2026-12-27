using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using YuviAI.Domain.Entities;
using YuviAI.Domain.Enums;
using YuviAI.Infrastructure.Persistence;

namespace YuviAI.Tests.Unit;

public sealed class PersistenceModelTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;

    public PersistenceModelTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
    }

    [Fact]
    public async Task SaveChanges_SetsCreatedAtAndUpdatedAt_Automatically()
    {
        var user = new ApplicationUser
        {
            UserName = "tester@yuviai.local",
            Email = "tester@yuviai.local",
            DisplayName = "Tester"
        };
        _db.Users.Add(user);

        var conversation = new Conversation
        {
            UserId = user.Id,
            Title = "Initial"
        };
        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync();

        var createdAt = conversation.CreatedAt;
        var initialUpdatedAt = conversation.UpdatedAt;
        Assert.NotEqual(default, createdAt);
        Assert.Equal(createdAt, initialUpdatedAt);

        await Task.Delay(15);
        conversation.Title = "Renamed";
        await _db.SaveChangesAsync();

        Assert.Equal(createdAt, conversation.CreatedAt);
        Assert.True(conversation.UpdatedAt > initialUpdatedAt);
    }

    [Fact]
    public async Task SoftDeleteFilter_HidesConversationAndMessagesFromDefaultQueries()
    {
        var user = new ApplicationUser
        {
            UserName = "soft@yuviai.local",
            Email = "soft@yuviai.local",
            DisplayName = "Soft Delete User"
        };
        _db.Users.Add(user);

        var activeConversation = new Conversation { UserId = user.Id, Title = "Active" };
        var deletedConversation = new Conversation
        {
            UserId = user.Id,
            Title = "Deleted",
            IsDeleted = true,
            DeletedAt = DateTimeOffset.UtcNow
        };
        _db.Conversations.AddRange(activeConversation, deletedConversation);

        _db.Messages.AddRange(
            new Message { ConversationId = activeConversation.Id, Role = MessageRole.User, Content = "Hello" },
            new Message { ConversationId = deletedConversation.Id, Role = MessageRole.User, Content = "Hidden" }
        );
        await _db.SaveChangesAsync();

        Assert.Single(await _db.Conversations.ToListAsync());
        Assert.Single(await _db.Messages.ToListAsync());
        Assert.Equal(2, await _db.Conversations.IgnoreQueryFilters().CountAsync());
        Assert.Equal(2, await _db.Messages.IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task MessageFeedback_EnforcesUniquePerMessageAndUser()
    {
        var user = new ApplicationUser
        {
            UserName = "fb@yuviai.local",
            Email = "fb@yuviai.local",
            DisplayName = "Feedback User"
        };
        var conversation = new Conversation { User = user, Title = "Chat" };
        var message = new Message { Conversation = conversation, Role = MessageRole.Assistant, Content = "Hi!" };

        _db.Users.Add(user);
        _db.Conversations.Add(conversation);
        _db.Messages.Add(message);
        await _db.SaveChangesAsync();

        _db.MessageFeedbacks.Add(new MessageFeedback { MessageId = message.Id, UserId = user.Id, IsPositive = true });
        await _db.SaveChangesAsync();

        _db.MessageFeedbacks.Add(new MessageFeedback { MessageId = message.Id, UserId = user.Id, IsPositive = false });
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public void RefreshToken_IsActive_ReflectsRevocationAndExpiry()
    {
        var active = new RefreshToken { TokenHash = "a", ExpiresAt = DateTimeOffset.UtcNow.AddDays(1) };
        var revoked = new RefreshToken { TokenHash = "b", ExpiresAt = DateTimeOffset.UtcNow.AddDays(1), RevokedAt = DateTimeOffset.UtcNow };
        var expired = new RefreshToken { TokenHash = "c", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1) };

        Assert.True(active.IsActive);
        Assert.False(revoked.IsActive);
        Assert.False(expired.IsActive);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
