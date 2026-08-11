namespace EventFlow.API.Entities;

public class EventWaitlist
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public Event Event { get; set; } = null!;

    public AppUser User { get; set; } = null!;
}
