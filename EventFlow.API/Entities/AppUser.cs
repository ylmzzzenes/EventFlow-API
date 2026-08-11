using Microsoft.AspNetCore.Identity;

namespace EventFlow.API.Entities;

public class AppUser : IdentityUser
{
    public ICollection<EventRegistration> Registrations { get; set; } = new List<EventRegistration>();

    public ICollection<EventWaitlist> WaitlistEntries { get; set; } = new List<EventWaitlist>();
}
