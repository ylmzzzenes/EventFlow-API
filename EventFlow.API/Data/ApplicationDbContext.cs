using EventFlow.API.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EventFlow.API.Data;

public class ApplicationDbContext : IdentityDbContext<AppUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Event> Events { get; set; }

    public DbSet<EventCategory> EventCategories { get; set; }

    public DbSet<EventRegistration> EventRegistrations { get; set; }

    public DbSet<EventWaitlist> EventWaitlists { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<EventRegistration>()
            .HasIndex(r => new { r.EventId, r.UserId })
            .IsUnique();

        builder.Entity<EventWaitlist>()
            .HasIndex(w => new { w.EventId, w.UserId })
            .IsUnique();

        builder.Entity<Event>()
            .HasOne(e => e.EventCategory)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.EventCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Event>()
            .HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Event>().Property(e => e.Title).HasMaxLength(200);
        builder.Entity<Event>().Property(e => e.Description).HasMaxLength(2000);
        builder.Entity<Event>().Property(e => e.Location).HasMaxLength(200);

        builder.Entity<EventCategory>().Property(c => c.Name).HasMaxLength(100);
    }
}
