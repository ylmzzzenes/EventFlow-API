namespace EventFlow.API.Entities;

public class Event
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Location { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int Capacity { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public int EventCategoryId { get; set; }

    public EventCategory EventCategory { get; set; } = null!;

    public string? CreatedByUserId { get; set; }

    public AppUser? CreatedByUser { get; set; }

    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();

    public ICollection<EventWaitlist> WaitlistEntries { get; set; } = new List<EventWaitlist>();
}
