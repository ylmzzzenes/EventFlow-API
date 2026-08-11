using EventFlow.API.Data;
using EventFlow.API.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.Tests;

public sealed class TestDbContextFactory : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public ApplicationDbContext Context { get; }

    private TestDbContextFactory(SqliteConnection connection, ApplicationDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public static async Task<TestDbContextFactory> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();

        return new TestDbContextFactory(connection, context);
    }

    public async Task<(EventCategory Category, Event Event)> SeedEventAsync(
        int capacity,
        string title = "Test Event")
    {
        var category = new EventCategory { Name = "Test Category" };
        Context.EventCategories.Add(category);
        await Context.SaveChangesAsync();

        var eventEntity = new Event
        {
            Title = title,
            Description = "Test description",
            Location = "Test location",
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(2),
            Capacity = capacity,
            EventCategoryId = category.Id,
            CreatedDate = DateTime.UtcNow
        };

        Context.Events.Add(eventEntity);
        await Context.SaveChangesAsync();

        return (category, eventEntity);
    }

    public async Task<AppUser> SeedUserAsync(string userId, string userName)
    {
        var user = new AppUser
        {
            Id = userId,
            UserName = userName,
            NormalizedUserName = userName.ToUpperInvariant(),
            Email = $"{userName}@test.local",
            NormalizedEmail = $"{userName}@test.local".ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString()
        };

        Context.Users.Add(user);
        await Context.SaveChangesAsync();

        return user;
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
