namespace EventFlow.API.Entities;

public class EventRegistration
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

    public Event Event { get; set; } = null!;

    public AppUser User { get; set; } = null!;
}
