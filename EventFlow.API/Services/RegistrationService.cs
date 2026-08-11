using EventFlow.API.Data;
using EventFlow.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.API.Services;

public class RegistrationService : IRegistrationService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RegistrationService> _logger;

    public RegistrationService(ApplicationDbContext context, ILogger<RegistrationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ServiceResult> RegisterAsync(int eventId, string userId)
    {
        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;

        var eventEntity = await _context.Events
            .Where(e => e.Id == eventId)
            .Select(e => new { e.Id, e.Capacity })
            .FirstOrDefaultAsync();

        if (eventEntity is null)
        {
            return ServiceResult.Fail("NotFound", "Event not found.");
        }

        var alreadyRegistered = await _context.EventRegistrations
            .AnyAsync(r => r.EventId == eventId && r.UserId == userId);

        if (alreadyRegistered)
        {
            _logger.LogWarning(
                "User {UserId} attempted duplicate registration for Event {EventId}",
                userId,
                eventId);

            return ServiceResult.Fail("Conflict", "You are already registered for this event.");
        }

        var alreadyOnWaitlist = await _context.EventWaitlists
            .AnyAsync(w => w.EventId == eventId && w.UserId == userId);

        if (alreadyOnWaitlist)
        {
            _logger.LogWarning(
                "User {UserId} attempted duplicate waitlist join for Event {EventId}",
                userId,
                eventId);

            return ServiceResult.Fail("Conflict", "You are already on the waitlist for this event.");
        }

        var registrationCount = await _context.EventRegistrations
            .CountAsync(r => r.EventId == eventId);

        if (registrationCount >= eventEntity.Capacity)
        {
            var waitlistEntry = new EventWaitlist
            {
                EventId = eventId,
                UserId = userId,
                JoinedAt = DateTime.UtcNow
            };

            _context.EventWaitlists.Add(waitlistEntry);
            await _context.SaveChangesAsync();

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            _logger.LogInformation(
                "User {UserId} joined waitlist for Event {EventId} (capacity full)",
                userId,
                eventId);

            return ServiceResult.Success(new
            {
                status = "Waitlisted",
                waitlistEntry.Id,
                waitlistEntry.EventId,
                waitlistEntry.UserId,
                waitlistEntry.JoinedAt
            });
        }

        var registration = new EventRegistration
        {
            EventId = eventId,
            UserId = userId,
            RegistrationDate = DateTime.UtcNow
        };

        _context.EventRegistrations.Add(registration);
        await _context.SaveChangesAsync();

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        _logger.LogInformation(
            "User {UserId} registered for Event {EventId}",
            userId,
            eventId);

        return ServiceResult.Success(new
        {
            status = "Registered",
            registration.Id,
            registration.EventId,
            registration.UserId,
            registration.RegistrationDate
        });
    }

    public async Task<ServiceResult> CancelRegistrationAsync(int eventId, string userId)
    {
        var registration = await _context.EventRegistrations
            .FirstOrDefaultAsync(r => r.EventId == eventId && r.UserId == userId);

        if (registration is null)
        {
            var waitlistEntry = await _context.EventWaitlists
                .FirstOrDefaultAsync(w => w.EventId == eventId && w.UserId == userId);

            if (waitlistEntry is null)
            {
                return ServiceResult.Fail("NotFound", "Registration or waitlist entry not found.");
            }

            _context.EventWaitlists.Remove(waitlistEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "User {UserId} left waitlist for Event {EventId}",
                userId,
                eventId);

            return ServiceResult.Success(new
            {
                message = "Removed from waitlist.",
                promotedFromWaitlist = (object?)null
            });
        }

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;

        _context.EventRegistrations.Remove(registration);

        var nextWaitlistEntry = await _context.EventWaitlists
            .Where(w => w.EventId == eventId)
            .OrderBy(w => w.JoinedAt)
            .FirstOrDefaultAsync();

        var promoted = false;

        if (nextWaitlistEntry is not null)
        {
            var promotedUserId = nextWaitlistEntry.UserId;

            _context.EventWaitlists.Remove(nextWaitlistEntry);

            var promotedRegistration = new EventRegistration
            {
                EventId = eventId,
                UserId = promotedUserId,
                RegistrationDate = DateTime.UtcNow
            };

            _context.EventRegistrations.Add(promotedRegistration);
            promoted = true;

            _logger.LogInformation(
                "User {PromotedUserId} promoted from waitlist to registration for Event {EventId} after User {CancelledUserId} cancelled",
                promotedUserId,
                eventId,
                userId);
        }

        await _context.SaveChangesAsync();

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return ServiceResult.Success(new
        {
            message = "Registration cancelled.",
            promotedFromWaitlist = promoted
                ? new { status = "Registered", eventId }
                : null
        });
    }
}
