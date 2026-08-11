using EventFlow.API.Data;
using EventFlow.API.DTOs;
using EventFlow.API.Entities;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.API.Services;

public class EventService : IEventService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;

    private readonly ApplicationDbContext _context;
    private readonly ILogger<EventService> _logger;

    public EventService(ApplicationDbContext context, ILogger<EventService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResult<EventResponseDto>> GetAllAsync(
        string? search,
        int? categoryId,
        DateTime? startDate,
        DateTime? endDate,
        int page,
        int pageSize)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1)
        {
            pageSize = DefaultPageSize;
        }

        if (pageSize > MaxPageSize)
        {
            pageSize = MaxPageSize;
        }

        IQueryable<Event> query = _context.Events
            .AsNoTracking()
            .Include(e => e.EventCategory);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(e =>
                e.Title.Contains(search) ||
                (e.Description != null && e.Description.Contains(search)) ||
                (e.Location != null && e.Location.Contains(search)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(e => e.EventCategoryId == categoryId.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(e => e.StartDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(e => e.EndDate <= endDate.Value);
        }

        var totalCount = await query.CountAsync();

        var events = await query
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<EventResponseDto>
        {
            Items = events.Select(MapToResponseDto).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<EventResponseDto?> GetByIdAsync(int id)
    {
        var eventEntity = await _context.Events
            .AsNoTracking()
            .Include(e => e.EventCategory)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (eventEntity is null)
        {
            return null;
        }

        return MapToResponseDto(eventEntity);
    }

    public async Task<ServiceResult> CreateAsync(EventCreateDto createDto, string userId)
    {
        var dateError = ValidateEventDates(createDto.StartDate, createDto.EndDate);
        if (dateError is not null)
        {
            return ServiceResult.Fail("BadRequest", dateError);
        }

        var categoryExists = await _context.EventCategories
            .AnyAsync(c => c.Id == createDto.EventCategoryId);

        if (!categoryExists)
        {
            return ServiceResult.Fail("BadRequest", "EventCategoryId is invalid.");
        }

        var eventEntity = new Event
        {
            Title = createDto.Title,
            Description = createDto.Description,
            Location = createDto.Location,
            StartDate = createDto.StartDate,
            EndDate = createDto.EndDate,
            Capacity = createDto.Capacity,
            EventCategoryId = createDto.EventCategoryId,
            CreatedByUserId = userId,
            CreatedDate = DateTime.UtcNow
        };

        _context.Events.Add(eventEntity);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "User {UserId} created Event {EventId} with title {EventTitle}",
            userId,
            eventEntity.Id,
            eventEntity.Title);

        var response = await GetByIdAsync(eventEntity.Id);
        return ServiceResult.Success(response);
    }

    public async Task<ServiceResult> UpdateAsync(
        int id,
        EventUpdateDto updateDto,
        string userId,
        bool isAdmin)
    {
        var dateError = ValidateEventDates(updateDto.StartDate, updateDto.EndDate);
        if (dateError is not null)
        {
            return ServiceResult.Fail("BadRequest", dateError);
        }

        var existing = await _context.Events.FindAsync(id);

        if (existing is null)
        {
            return ServiceResult.Fail("NotFound", "Event not found.");
        }

        if (!isAdmin && existing.CreatedByUserId != userId)
        {
            return ServiceResult.Fail("Forbidden", "You can only update events you created.");
        }

        var categoryExists = await _context.EventCategories
            .AnyAsync(c => c.Id == updateDto.EventCategoryId);

        if (!categoryExists)
        {
            return ServiceResult.Fail("BadRequest", "EventCategoryId is invalid.");
        }

        var registrationCount = await _context.EventRegistrations
            .CountAsync(r => r.EventId == id);

        if (updateDto.Capacity < registrationCount)
        {
            return ServiceResult.Fail(
                "BadRequest",
                $"Capacity cannot be less than current registration count ({registrationCount}).");
        }

        existing.Title = updateDto.Title;
        existing.Description = updateDto.Description;
        existing.Location = updateDto.Location;
        existing.StartDate = updateDto.StartDate;
        existing.EndDate = updateDto.EndDate;
        existing.Capacity = updateDto.Capacity;
        existing.EventCategoryId = updateDto.EventCategoryId;

        await _context.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var existing = await _context.Events.FindAsync(id);

        if (existing is null)
        {
            return false;
        }

        var eventTitle = existing.Title;

        _context.Events.Remove(existing);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "User {UserId} deleted Event {EventId} with title {EventTitle}",
            userId,
            id,
            eventTitle);

        return true;
    }

    private static string? ValidateEventDates(DateTime startDate, DateTime endDate)
    {
        if (endDate < startDate)
        {
            return "EndDate cannot be earlier than StartDate.";
        }

        return null;
    }

    private static EventResponseDto MapToResponseDto(Event eventEntity)
    {
        return new EventResponseDto
        {
            Id = eventEntity.Id,
            Title = eventEntity.Title,
            Description = eventEntity.Description,
            Location = eventEntity.Location,
            StartDate = eventEntity.StartDate,
            EndDate = eventEntity.EndDate,
            Capacity = eventEntity.Capacity,
            CreatedDate = eventEntity.CreatedDate,
            EventCategoryId = eventEntity.EventCategoryId,
            CreatedByUserId = eventEntity.CreatedByUserId,
            Category = eventEntity.EventCategory is null
                ? null
                : new CategoryResponseDto
                {
                    Id = eventEntity.EventCategory.Id,
                    Name = eventEntity.EventCategory.Name
                }
        };
    }
}
