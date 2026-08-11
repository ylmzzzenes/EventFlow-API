using EventFlow.API.Data;
using EventFlow.API.DTOs;
using EventFlow.API.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryResponseDto>>> GetAll()
    {
        var categories = await _context.EventCategories.ToListAsync();

        var response = categories.Select(MapToResponseDto).ToList();

        return Ok(response);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<CategoryResponseDto>> GetById(int id)
    {
        var category = await _context.EventCategories.FindAsync(id);

        if (category is null)
        {
            return NotFound();
        }

        return Ok(MapToResponseDto(category));
    }

    [Authorize(Roles = $"{Roles.Organizer},{Roles.Admin}")]
    [HttpPost]
    public async Task<ActionResult<CategoryResponseDto>> Create(CategoryCreateDto createDto)
    {
        var category = new EventCategory
        {
            Name = createDto.Name
        };

        _context.EventCategories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, MapToResponseDto(category));
    }

    [Authorize(Roles = $"{Roles.Organizer},{Roles.Admin}")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, CategoryCreateDto updateDto)
    {
        var existing = await _context.EventCategories.FindAsync(id);

        if (existing is null)
        {
            return NotFound();
        }

        existing.Name = updateDto.Name;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _context.EventCategories.FindAsync(id);

        if (existing is null)
        {
            return NotFound();
        }

        var hasEvents = await _context.Events.AnyAsync(e => e.EventCategoryId == id);

        if (hasEvents)
        {
            return BadRequest(new { message = "Cannot delete category while it has events." });
        }

        _context.EventCategories.Remove(existing);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static CategoryResponseDto MapToResponseDto(EventCategory category)
    {
        return new CategoryResponseDto
        {
            Id = category.Id,
            Name = category.Name
        };
    }
}
