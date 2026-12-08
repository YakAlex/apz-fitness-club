using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Notifications.Handlers;
using FitnessClub.Application.Training;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Common;
using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Training;
using FitnessClub.Infrastructure.Integration;
using FitnessClub.Infrastructure.Messaging;
using FitnessClub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

// Консольні перевірки: спершу доменні правила без БД, потім сценарії зі SQLite
var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAIL: {name}");
    Console.WriteLine($"PASS: {name}");
    passed++;
}
void Reject(Action action, string name)
{
    try { action(); }
    catch (DomainRuleException) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: операцію прийнято");
}
async Task RejectAsync<TException>(Func<Task> action, string name) where TException : Exception
{
    try { await action(); }
    catch (TException) { Check(true, name); return; }
    throw new Exception($"FAIL: {name}: очікувався {typeof(TException).Name}");
}

var now = new DateTime(2026, 12, 8, 10, 0, 0);
var today = DateOnly.FromDateTime(now);

// --- Domain: контекст Membership ---
Reject(() => new PersonName(" A "), "Закоротке ім'я відхилено");
Reject(() => new Email("olena.example.com"), "Пошта без @ відхилена");
Check(new Email(" Olena@Example.com ") == new Email("olena@example.com"), "Value Object Email: нормалізація і рівність за значенням");
var member = new Member(new PersonName("Олена Коваль"), new Email("olena@example.com"), today);
Reject(() => member.BuySubscription(MembershipPlan.Monthly, today.AddDays(-1), today), "Абонемент заднім числом відхилено");
var sub = member.BuySubscription(MembershipPlan.Monthly, today, today);
Check(sub.EndDate == new DateOnly(2027, 1, 7), "Місячний абонемент діє до 07.01.2027");
Check(member.HasActiveSubscription(today) && !member.HasActiveSubscription(today.AddMonths(2)), "Активність абонемента за датою");
Reject(() => member.BuySubscription(MembershipPlan.Annual, today.AddDays(10), today), "Перетин абонементів заборонено");
member.BuySubscription(MembershipPlan.Quarterly, sub.EndDate.AddDays(1), today);
Check(member.Subscriptions.Count == 2, "Наступний абонемент після закінчення поточного прийнято");

// --- Domain: контекст Training ---
var title = new ClassTitle("Пілатес");
Reject(() => new GroupClass(title, "Тренер", now.AddHours(-1), 60, 5, now), "Заняття в минулому відхилено");
Reject(() => new GroupClass(title, "Тренер", now.AddDays(1), 10, 5, now), "Закоротка тривалість відхилена");
Reject(() => new GroupClass(title, "  ", now.AddDays(1), 60, 5, now), "Заняття без тренера відхилено");
var groupClass = new GroupClass(title, "Тренер", now.AddHours(3), 60, 1, now);
var memberA = Guid.NewGuid();
groupClass.Book(memberA, now);
Check(groupClass.FreePlaces == 0, "Запис зменшує кількість вільних місць");
Reject(() => groupClass.Book(memberA, now), "Повторний запис відхилено");
Reject(() => groupClass.Book(Guid.NewGuid(), now), "Перевищення місткості відхилено");
Reject(() => groupClass.CancelBooking(memberA, now.AddHours(1.5)), "Скасування менш ніж за 2 год відхилено");
groupClass.CancelBooking(memberA, now);
Check(groupClass.Bookings.Count == 0, "Скасування вчасно звільняє місце");
Reject(() => groupClass.Book(Guid.NewGuid(), now.AddHours(3)), "Запис після початку заняття відхилено");


// --- Application + Infrastructure: тимчасова БД SQLite і контейнер залежностей, як у WebApi ---
var file = Path.Combine(Path.GetTempPath(), $"fitness-check-{Guid.NewGuid():N}.db");
var options = new DbContextOptionsBuilder<FitnessDbContext>().UseSqlite($"Data Source={file};Pooling=False").Options;
var published = new List<IEvent>();
var services = new ServiceCollection();
services.AddLogging();
services.AddDbContext<FitnessDbContext>(o => o.UseSqlite($"Data Source={file};Pooling=False"));
services.AddSingleton<TimeProvider>(new FixedClock(now));
services.AddScoped<IMemberStore, SqliteMemberStore>();
services.AddScoped<MemberService>();
services.AddScoped<IMembershipStatus>(sp => sp.GetRequiredService<MemberService>());
services.AddScoped<IClassStore, SqliteClassStore>();
services.AddScoped<IMembershipGateway, MembershipGateway>();
services.AddScoped<ClassService>();
services.AddScoped<INotificationStore, SqliteNotificationStore>();
services.AddScoped<NotificationService>();
services.AddScoped<IEventBus, InProcessEventBus>();
services.AddScoped(typeof(IEventHandler<>), typeof(EventLogHandler<>));
services.AddScoped<IEventHandler<MemberRegistered>, WelcomeNotificationHandler>();
services.AddScoped<IEventHandler<SubscriptionPurchased>, SubscriptionNotificationHandler>();
services.AddScoped<IEventHandler<ClassBooked>, BookingConfirmationHandler>();
services.AddScoped<IEventHandler<BookingCancelled>, BookingCancelledHandler>();
// Додатковий обробник лише для перевірок: запам'ятовує всі опубліковані події
services.AddSingleton(published);
services.AddScoped(typeof(IEventHandler<>), typeof(RecordingHandler<>));
await using var provider = services.BuildServiceProvider();

int Count<T>() where T : IEvent => published.OfType<T>().Count();
try
{
    Guid olenaId, ivanId, classId;
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<FitnessDbContext>().Database.EnsureCreatedAsync();
        var members = sp.GetRequiredService<MemberService>();
        var classes = sp.GetRequiredService<ClassService>();

        olenaId = (await members.Register("Олена Коваль", "olena@example.com")).Id;
        ivanId = (await members.Register("Іван Петренко", "ivan@example.com")).Id;
        Check(Count<MemberRegistered>() == 2 && published.OfType<MemberRegistered>().First().MemberId == olenaId,
            "Подія MemberRegistered опублікована для кожного нового учасника");
        await RejectAsync<ConflictException>(() => members.Register("Інша Олена", "OLENA@example.com"), "Дубль пошти -> конфлікт");
        Check(Count<MemberRegistered>() == 2, "Відхилена реєстрація не породжує подію");

        await members.BuySubscription(olenaId, "monthly", null);
        var purchased = published.OfType<SubscriptionPurchased>().Single();
        Check(purchased.MemberId == olenaId && purchased.EndDate == new DateOnly(2027, 1, 7), "Подія SubscriptionPurchased містить термін дії");
        await RejectAsync<DomainRuleException>(() => members.BuySubscription(olenaId, "Weekly", null), "Невідомий тип абонемента відхилено");

        classId = (await classes.Schedule("Функціональний тренінг", "Андрій Мельник", now.AddDays(1), 60, 2)).Id;
        var booked = await classes.Book(classId, olenaId);
        Check(booked.MemberIds.Contains(olenaId), "Учасник з абонементом записався (взаємодія контекстів)");
        var bookedEvent = published.OfType<ClassBooked>().Single();
        Check(bookedEvent.ClassId == classId && bookedEvent.MemberId == olenaId && bookedEvent.FreePlaces == 1,
            "Подія ClassBooked опублікована з актуальною кількістю місць");
        await RejectAsync<DomainRuleException>(() => classes.Book(classId, ivanId), "Учасник без абонемента не може записатися");
        Check(Count<ClassBooked>() == 1, "Відхилений запис не породжує подію");
    }
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        var members = sp.GetRequiredService<MemberService>();
        var classes = sp.GetRequiredService<ClassService>();
        var notifications = sp.GetRequiredService<NotificationService>();

        Check((await classes.Get(classId)).MemberIds.SequenceEqual([olenaId]), "Запис зберігся після нового DbContext");
        Check((await members.Get(olenaId)).HasActiveSubscription, "Абонемент зберігся в БД");

        // Обробники подій контексту Notifications створили сповіщення
        var texts = (await notifications.ListForMember(olenaId)).Select(n => n.Text).ToArray();
        Check(texts.Length == 3 && texts[0].StartsWith("Вітаємо") && texts[1].Contains("Monthly") && texts[2].Contains("Функціональний тренінг"),
            "Обробники створили 3 сповіщення: вітання, абонемент, запис");
        Check((await notifications.ListForMember(ivanId)).Count == 1, "Учасник без абонемента отримав лише вітання");

        await classes.CancelBooking(classId, olenaId);
        Check(Count<BookingCancelled>() == 1 && (await notifications.ListForMember(olenaId)).Last().Text.Contains("скасовано"),
            "Скасування -> подія BookingCancelled і сповіщення");

        await classes.Book(classId, olenaId);
        await RejectAsync<DomainRuleException>(() => classes.Book(classId, olenaId), "Правила діють після завантаження з БД");
        await RejectAsync<NotFoundException>(() => classes.Get(Guid.NewGuid()), "Відсутнє заняття -> 404");
    }
    // Два запити одночасно прочитали заняття з останнім вільним місцем
    await using var first = new FitnessDbContext(options);
    await using var second = new FitnessDbContext(options);
    var firstStore = new SqliteClassStore(first);
    var secondStore = new SqliteClassStore(second);
    var copy1 = (await firstStore.Find(classId, default))!;
    var copy2 = (await secondStore.Find(classId, default))!;
    copy1.Book(Guid.NewGuid(), now);
    copy2.Book(Guid.NewGuid(), now);
    await firstStore.Save(default);
    await RejectAsync<ConflictException>(() => secondStore.Save(default), "Одночасний запис на останнє місце відхилено");
}
finally
{
    if (File.Exists(file)) File.Delete(file);
}
Console.WriteLine($"Усі перевірки пройдено: {passed}.");

// Фіксований час, щоб перевірки не залежали від поточної дати
sealed class FixedClock(DateTime local) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(local, TimeSpan.Zero);
}

// Тестовий обробник: фіксує кожну подію, що пройшла через шину
sealed class RecordingHandler<TEvent>(List<IEvent> log) : IEventHandler<TEvent> where TEvent : IEvent
{
    public Task Handle(TEvent @event, CancellationToken ct)
    {
        log.Add(@event);
        return Task.CompletedTask;
    }
}
