using EventFlow.API.DTOs;

namespace EventFlow.API.Services;

public interface IEventService
{
    Task<PagedResult<EventResponseDto>> GetAllAsync(
        string? search,
        int? categoryId,
        DateTime? startDate,
        DateTime? endDate,
        int page,
        int pageSize);

    Task<EventResponseDto?> GetByIdAsync(int id);

    Task<ServiceResult> CreateAsync(EventCreateDto createDto, string userId);

    Task<ServiceResult> UpdateAsync(int id, EventUpdateDto updateDto, string userId, bool isAdmin);

    Task<bool> DeleteAsync(int id, string userId);
}
