using FitnessClub.Application.Membership.Plans;
using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Training;
using FitnessClub.Infrastructure.Persistence;

namespace FitnessClub.WebApi.Persistence;

// Створення БД і початкові дані для демонстрації
public sealed class DemoDataSeeder(FitnessDbContext db, IMembershipPlanCatalog plans, TimeProvider clock)
{
    public void Seed()
    {
        db.Database.EnsureCreated();
        if (db.Members.Any())
            return;

        var now = clock.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);
        var olena = new Member(new PersonName("Олена Коваль"), new Email("olena.koval@example.com"), today);
        olena.BuySubscription(plans.Get("Monthly"), today, today);
        var ivan = new Member(new PersonName("Іван Петренко"), new Email("ivan.petrenko@example.com"), today);
        db.Members.AddRange(olena, ivan);
        db.Classes.AddRange(
            new GroupClass(new ClassTitle("Функціональний тренінг"), "Андрій Мельник", today.AddDays(1).ToDateTime(new TimeOnly(18, 0)), 60, 2, now),
            new GroupClass(new ClassTitle("Йога для початківців"), "Марія Бондар", today.AddDays(2).ToDateTime(new TimeOnly(9, 0)), 75, 10, now));
        db.SaveChanges();
    }
}
