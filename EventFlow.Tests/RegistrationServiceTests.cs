using EventFlow.API.Entities;
using EventFlow.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventFlow.Tests;

public class RegistrationServiceTests
{
    [Fact]
    public async Task RegisterAsync_WhenCapacityAvailable_CreatesRegistration()
    {
        // Arrange
        await using var db = await TestDbContextFactory.CreateAsync();
        var (_, eventEntity) = await db.SeedEventAsync(capacity: 2);
        await db.SeedUserAsync("user-1", "alice");

        var service = new RegistrationService(db.Context, NullLogger<RegistrationService>.Instance);

        // Act
        var result = await service.RegisterAsync(eventEntity.Id, "user-1");

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotNull(result.Data);

        var registrationCount = await db.Context.EventRegistrations
            .CountAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-1");

        Assert.Equal(1, registrationCount);
        Assert.Equal(0, await db.Context.EventWaitlists.CountAsync());
    }

    [Fact]
    public async Task RegisterAsync_WhenUserAlreadyRegistered_ReturnsConflict()
    {
        // Arrange
        await using var db = await TestDbContextFactory.CreateAsync();
        var (_, eventEntity) = await db.SeedEventAsync(capacity: 5);
        await db.SeedUserAsync("user-1", "alice");

        var service = new RegistrationService(db.Context, NullLogger<RegistrationService>.Instance);
        await service.RegisterAsync(eventEntity.Id, "user-1");

        // Act
        var result = await service.RegisterAsync(eventEntity.Id, "user-1");

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal("Conflict", result.ErrorType);

        var registrationCount = await db.Context.EventRegistrations
            .CountAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-1");

        Assert.Equal(1, registrationCount);
    }

    [Fact]
    public async Task RegisterAsync_WhenEventIsFull_AddsUserToWaitlist()
    {
        // Arrange
        await using var db = await TestDbContextFactory.CreateAsync();
        var (_, eventEntity) = await db.SeedEventAsync(capacity: 1);
        await db.SeedUserAsync("user-1", "alice");
        await db.SeedUserAsync("user-2", "bob");

        var service = new RegistrationService(db.Context, NullLogger<RegistrationService>.Instance);
        await service.RegisterAsync(eventEntity.Id, "user-1");

        // Act
        var result = await service.RegisterAsync(eventEntity.Id, "user-2");

        // Assert
        Assert.True(result.Succeeded);

        var waitlistEntry = await db.Context.EventWaitlists
            .SingleOrDefaultAsync(w => w.EventId == eventEntity.Id && w.UserId == "user-2");

        Assert.NotNull(waitlistEntry);
        Assert.Equal(1, await db.Context.EventRegistrations.CountAsync(r => r.EventId == eventEntity.Id));
        Assert.False(await db.Context.EventRegistrations
            .AnyAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-2"));
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenWaitlistExists_PromotesOldestWaitlistedUser()
    {
        // Arrange
        await using var db = await TestDbContextFactory.CreateAsync();
        var (_, eventEntity) = await db.SeedEventAsync(capacity: 1);
        await db.SeedUserAsync("user-1", "alice");
        await db.SeedUserAsync("user-2", "bob");
        await db.SeedUserAsync("user-3", "carol");

        var service = new RegistrationService(db.Context, NullLogger<RegistrationService>.Instance);

        await service.RegisterAsync(eventEntity.Id, "user-1");
        await service.RegisterAsync(eventEntity.Id, "user-2");
        await service.RegisterAsync(eventEntity.Id, "user-3");

        // Act
        var result = await service.CancelRegistrationAsync(eventEntity.Id, "user-1");

        // Assert
        Assert.True(result.Succeeded);

        Assert.False(await db.Context.EventRegistrations
            .AnyAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-1"));

        Assert.True(await db.Context.EventRegistrations
            .AnyAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-2"));

        Assert.False(await db.Context.EventWaitlists
            .AnyAsync(w => w.EventId == eventEntity.Id && w.UserId == "user-2"));

        Assert.True(await db.Context.EventWaitlists
            .AnyAsync(w => w.EventId == eventEntity.Id && w.UserId == "user-3"));

        Assert.Equal(1, await db.Context.EventRegistrations.CountAsync(r => r.EventId == eventEntity.Id));
    }

    [Fact]
    public async Task CancelRegistrationAsync_WhenUserOnWaitlist_RemovesWaitlistEntry()
    {
        // Arrange
        await using var db = await TestDbContextFactory.CreateAsync();
        var (_, eventEntity) = await db.SeedEventAsync(capacity: 1);
        await db.SeedUserAsync("user-1", "alice");
        await db.SeedUserAsync("user-2", "bob");

        var service = new RegistrationService(db.Context, NullLogger<RegistrationService>.Instance);
        await service.RegisterAsync(eventEntity.Id, "user-1");
        await service.RegisterAsync(eventEntity.Id, "user-2");

        // Act
        var result = await service.CancelRegistrationAsync(eventEntity.Id, "user-2");

        // Assert
        Assert.True(result.Succeeded);
        Assert.False(await db.Context.EventWaitlists
            .AnyAsync(w => w.EventId == eventEntity.Id && w.UserId == "user-2"));
        Assert.True(await db.Context.EventRegistrations
            .AnyAsync(r => r.EventId == eventEntity.Id && r.UserId == "user-1"));
    }
}
