using System.ComponentModel.DataAnnotations;

namespace EventFlow.API.DTOs;

public class EventUpdateDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Capacity must be at least 1.")]
    public int Capacity { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "EventCategoryId must be a valid category id.")]
    public int EventCategoryId { get; set; }
}
