using System.ComponentModel.DataAnnotations;

namespace EventFlow.API.DTOs;

public class AssignRoleDto
{
    [Required]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;
}
