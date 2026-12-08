using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Notifications;
using FitnessClub.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace FitnessClub.Infrastructure.Persistence;

// EF Core: відображення доменних агрегатів на таблиці SQLite
public sealed class FitnessDbContext(DbContextOptions<FitnessDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<GroupClass> Classes => Set<GroupClass>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // --- Контекст Membership ---
        var member = model.Entity<Member>();
        member.HasKey(m => m.Id);
        member.Property(m => m.Name).HasConversion(v => v.Value, v => new PersonName(v)).HasMaxLength(100);
        member.Property(m => m.Email).HasConversion(v => v.Value, v => new Email(v)).HasMaxLength(100);
        member.HasIndex(m => m.Email).IsUnique();
        member.HasMany(m => m.Subscriptions).WithOne().HasForeignKey("MemberId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        member.Navigation(m => m.Subscriptions).HasField("_subscriptions").UsePropertyAccessMode(PropertyAccessMode.Field);

        var subscription = model.Entity<Subscription>();
        subscription.HasKey(s => s.Id);
        subscription.Property(s => s.Id).ValueGeneratedNever();
        subscription.Property(s => s.Plan).HasConversion<string>().HasMaxLength(20);

        // --- Контекст Training ---
        var groupClass = model.Entity<GroupClass>();
        groupClass.ToTable("Classes");
        groupClass.HasKey(c => c.Id);
        groupClass.Property(c => c.Title).HasConversion(v => v.Value, v => new ClassTitle(v)).HasMaxLength(80);
        groupClass.Property(c => c.Coach).HasMaxLength(100);
        groupClass.Property(c => c.Version).IsConcurrencyToken();
        groupClass.Ignore(c => c.FreePlaces);
        groupClass.HasMany(c => c.Bookings).WithOne().HasForeignKey("ClassId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        groupClass.Navigation(c => c.Bookings).HasField("_bookings").UsePropertyAccessMode(PropertyAccessMode.Field);

        var booking = model.Entity<Booking>();
        booking.HasKey(b => b.Id);
        booking.Property(b => b.Id).ValueGeneratedNever();
        // Між контекстами немає зовнішнього ключа: Training зберігає лише MemberId
        booking.HasIndex("ClassId", nameof(Booking.MemberId)).IsUnique();

        // --- Контекст Notifications ---
        var notification = model.Entity<Notification>();
        notification.HasKey(n => n.Id);
        notification.Property(n => n.Text).HasMaxLength(500);
        notification.HasIndex(n => n.MemberId);
    }
}
