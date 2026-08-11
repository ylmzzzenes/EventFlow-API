using System.ComponentModel.DataAnnotations;

namespace EventFlow.API.DTOs;

public class CategoryCreateDto
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}
