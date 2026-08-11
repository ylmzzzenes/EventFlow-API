namespace EventFlow.API.DTOs;

public class EventResponseDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Location { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int Capacity { get; set; }

    public DateTime CreatedDate { get; set; }

    public int EventCategoryId { get; set; }

    public string? CreatedByUserId { get; set; }

    public CategoryResponseDto? Category { get; set; }
}
