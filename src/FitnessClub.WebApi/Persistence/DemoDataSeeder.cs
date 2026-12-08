using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Membership.Plans;
using FitnessClub.Domain.Training;
using FitnessClub.Infrastructure.Persistence;

namespace FitnessClub.WebApi.Persistence;

// Створення БД і початкові дані для демонстрації
public static class DemoDataSeeder
{
    public static void Seed(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FitnessDbContext>();
        db.Database.EnsureCreated();
        if (db.Members.Any())
            return;

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var olena = new Member(new PersonName("Олена Коваль"), new Email("olena.koval@example.com"), today);
        olena.BuySubscription(new MonthlyPlan(), today, today);
        var ivan = new Member(new PersonName("Іван Петренко"), new Email("ivan.petrenko@example.com"), today);
        db.Members.AddRange(olena, ivan);
        db.Classes.AddRange(
            new GroupClass(new ClassTitle("Функціональний тренінг"), "Андрій Мельник", today.AddDays(1).ToDateTime(new TimeOnly(18, 0)), 60, 2, now),
            new GroupClass(new ClassTitle("Йога для початківців"), "Марія Бондар", today.AddDays(2).ToDateTime(new TimeOnly(9, 0)), 75, 10, now));
        db.SaveChanges();
    }
}
