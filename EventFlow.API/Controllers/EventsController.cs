using System.Security.Claims;
using EventFlow.API.DTOs;
using EventFlow.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly IRegistrationService _registrationService;

    public EventsController(IEventService eventService, IRegistrationService registrationService)
    {
        _eventService = eventService;
        _registrationService = registrationService;
    }

    // Herkes görüntüleyebilir (User / Organizer / Admin ve anonim)
    [HttpGet]
    public async Task<ActionResult<PagedResult<EventResponseDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _eventService.GetAllAsync(
            search,
            categoryId,
            startDate,
            endDate,
            page,
            pageSize);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EventResponseDto>> GetById(int id)
    {
        var eventDto = await _eventService.GetByIdAsync(id);

        if (eventDto is null)
        {
            return NotFound();
        }

        return Ok(eventDto);
    }

    [Authorize(Roles = $"{Roles.Organizer},{Roles.Admin}")]
    [HttpPost]
    public async Task<IActionResult> Create(EventCreateDto createDto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _eventService.CreateAsync(createDto, userId);

        if (!result.Succeeded)
        {
            return MapError(result);
        }

        var created = (EventResponseDto)result.Data!;
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [Authorize(Roles = $"{Roles.Organizer},{Roles.Admin}")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, EventUpdateDto updateDto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var isAdmin = User.IsInRole(Roles.Admin);
        var result = await _eventService.UpdateAsync(id, updateDto, userId, isAdmin);

        if (!result.Succeeded)
        {
            return MapError(result);
        }

        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var deleted = await _eventService.DeleteAsync(id, userId);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    [Authorize(Roles = $"{Roles.User},{Roles.Organizer},{Roles.Admin}")]
    [HttpPost("{eventId}/register")]
    public async Task<IActionResult> Register(int eventId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _registrationService.RegisterAsync(eventId, userId);

        if (!result.Succeeded)
        {
            return MapError(result);
        }

        return Created(string.Empty, result.Data);
    }

    [Authorize(Roles = $"{Roles.User},{Roles.Organizer},{Roles.Admin}")]
    [HttpDelete("{eventId}/registration")]
    public async Task<IActionResult> CancelRegistration(int eventId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _registrationService.CancelRegistrationAsync(eventId, userId);

        if (!result.Succeeded)
        {
            return MapError(result);
        }

        return Ok(result.Data);
    }

    private IActionResult MapError(ServiceResult result)
    {
        return result.ErrorType switch
        {
            "NotFound" => NotFound(new { message = result.Message }),
            "Conflict" => Conflict(new { message = result.Message }),
            "BadRequest" => BadRequest(new { message = result.Message }),
            "Forbidden" => StatusCode(StatusCodes.Status403Forbidden, new { message = result.Message }),
            _ => StatusCode(StatusCodes.Status500InternalServerError, new { message = "An unexpected error occurred." })
        };
    }
}
