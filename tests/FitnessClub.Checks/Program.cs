using System.Diagnostics;
using System.Text.Json;
using AutoMapper;
using FitnessClub.Application;
using FitnessClub.Application.Common;
using FitnessClub.Application.Common.Caching;
using FitnessClub.Application.Common.Events;
using FitnessClub.Application.Common.Persistence;
using FitnessClub.Application.Membership;
using FitnessClub.Application.Membership.Events;
using FitnessClub.Application.Membership.Plans;
using FitnessClub.Application.Notifications;
using FitnessClub.Application.Notifications.Handlers;
using FitnessClub.Application.Training;
using FitnessClub.Application.Training.Events;
using FitnessClub.Domain.Common;
using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Membership.Plans;
using FitnessClub.Domain.Training;
using FitnessClub.Infrastructure;
using FitnessClub.Infrastructure.Persistence;
using FitnessClub.Infrastructure.Persistence.Repositories;
using FluentValidation;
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
MembershipPlan monthly = new MonthlyPlan(), quarterly = new QuarterlyPlan(), annual = new AnnualPlan();
var member = new Member(new PersonName("Олена Коваль"), new Email("olena@example.com"), today);
Reject(() => member.BuySubscription(monthly, today.AddDays(-1), today), "Абонемент заднім числом відхилено");
var sub = member.BuySubscription(monthly, today, today);
Check(sub.EndDate == new DateOnly(2027, 1, 7), "Місячний абонемент діє до 07.01.2027");
Check(member.HasActiveSubscription(today) && !member.HasActiveSubscription(today.AddMonths(2)), "Активність абонемента за датою");
Reject(() => member.BuySubscription(annual, today.AddDays(10), today), "Перетин абонементів заборонено");
member.BuySubscription(quarterly, sub.EndDate.AddDays(1), today);
Check(member.Subscriptions.Count == 2, "Наступний абонемент після закінчення поточного прийнято");

// --- SOLID: типи абонементів ---
// OCP: новий тип (тижневий пробний) додано класом-нащадком, Member і Subscription не змінювались
var trial = new Member(new PersonName("Пробний Учасник"), new Email("trial@example.com"), today);
Check(trial.BuySubscription(new TrialWeekPlan(), today, today).EndDate == today.AddDays(6), "OCP: новий тип абонемента працює без змін агрегату");
// LSP: базовий клас перевіряє контракт, тож некоректний нащадок не зіпсує стан агрегату
try { trial.BuySubscription(new BrokenPlan(), today.AddMonths(1), today); throw new Exception("FAIL: некоректний тип прийнято"); }
catch (InvalidOperationException) { Check(trial.Subscriptions.Count == 1, "LSP: тип, що порушує контракт EndDateFor, відхилено базовим класом"); }
var catalog = new MembershipPlanCatalog([monthly, quarterly, annual]);
Check(catalog.Get(" monthly ") is MonthlyPlan && catalog.Get("ANNUAL").Code == "Annual", "Каталог знаходить тип без урахування регістру");
Reject(() => catalog.Get("1"), "Числовий код типу відхилено, як і до рефакторингу");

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

// --- DIP: обробник залежить від абстракції INotificationSender, тому перевіряється без БД ---
var sender = new FakeSender();
await new WelcomeNotificationHandler(sender).Handle(new MemberRegistered(Guid.NewGuid(), "Олена Коваль", now), default);
Check(sender.Texts.Single().StartsWith("Вітаємо у фітнес-клубі, Олена Коваль"), "DIP: обробник події працює з підставною реалізацією відправника");

// --- Application + Infrastructure: тимчасова БД SQLite і ті самі реєстрації, що й у WebApi ---
var file = Path.Combine(Path.GetTempPath(), $"fitness-check-{Guid.NewGuid():N}.db");
var options = new DbContextOptionsBuilder<FitnessDbContext>().UseSqlite($"Data Source={file};Pooling=False").Options;
var published = new List<IEvent>();
var services = new ServiceCollection();
services.AddLogging();
services.AddApplication();
services.AddInfrastructure($"Data Source={file};Pooling=False");
services.AddSingleton<TimeProvider>(new FixedClock(now)); // замінює системний час
var cache = new FakeCache();
services.AddSingleton<ICacheStore>(cache); // кеш у пам'яті замість Memcached
// Додатковий обробник лише для перевірок: запам'ятовує всі опубліковані події
services.AddSingleton(published);
services.AddScoped(typeof(IEventHandler<>), typeof(RecordingHandler<>));
// Та сама перевірка графа, що й у WebApi: усі залежності зареєстровано, Scoped не потрапляє в Singleton
var validation = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
await using var provider = services.BuildServiceProvider(validation);

// --- DI: життєві цикли компонентів ---
using (var scope1 = provider.CreateScope())
using (var scope2 = provider.CreateScope())
{
    var a = scope1.ServiceProvider;
    var b = scope2.ServiceProvider;
    Check(ReferenceEquals(a.GetRequiredService<IMemberService>(), a.GetRequiredService<IMemberService>())
        && !ReferenceEquals(a.GetRequiredService<IMemberService>(), b.GetRequiredService<IMemberService>()),
        "Scoped: один сервіс у межах запиту, різні — для різних запитів");
    Check(ReferenceEquals(a.GetRequiredService<FitnessDbContext>(), a.GetRequiredService<FitnessDbContext>()),
        "Scoped: репозиторії та Unit of Work одного запиту працюють з одним DbContext");
    Check(ReferenceEquals(a.GetRequiredService<INotificationSender>(), a.GetRequiredService<INotificationReader>()),
        "INotificationSender і INotificationReader — один NotificationService у межах запиту");
    Check(!ReferenceEquals(a.GetRequiredService<IMapper>(), a.GetRequiredService<IMapper>())
        && ReferenceEquals(a.GetRequiredService<IConfigurationProvider>(), b.GetRequiredService<IConfigurationProvider>()),
        "Transient: IMapper створюється під кожне звернення, конфігурація мапінгу — спільний Singleton");
    Check(ReferenceEquals(a.GetRequiredService<IEventBus>(), b.GetRequiredService<IEventBus>())
        && ReferenceEquals(a.GetRequiredService<IMembershipPlanCatalog>(), b.GetRequiredService<IMembershipPlanCatalog>()),
        "Singleton: шина подій і каталог типів спільні для всіх запитів");
}

// --- DTO та AutoMapper ---
provider.GetRequiredService<IConfigurationProvider>().AssertConfigurationIsValid();
Check(true, "Конфігурація AutoMapper коректна: кожна властивість кожного DTO має джерело");
using (var scope = provider.CreateScope())
{
    var mapper = scope.ServiceProvider.GetRequiredService<IMapper>();
    var anna = new Member(new PersonName("Анна Бойко"), new Email("Anna.Boiko@Example.com"), today);
    anna.BuySubscription(monthly, today.AddMonths(2), today); // спершу пізніший, щоб перевірити порядок
    var current = anna.BuySubscription(monthly, today, today);
    var details = mapper.Map<MemberDetailsDto>(anna);
    Check(details.FullName == "Анна Бойко" && details.Email == "anna.boiko@example.com",
        "Value Object -> string: PersonName і Email перетворено конвертерами");
    Check(details.Subscriptions.Select(x => x.StartDate).SequenceEqual([today, today.AddMonths(2)]),
        "Колекція: абонементи перетворено на вкладені SubscriptionDto у хронологічному порядку");
    Check(details.HasActiveSubscription && details.ActiveUntil == current.EndDate,
        "Резолвери обчислили статус і дату закінчення абонемента за TimeProvider");
    var row = mapper.Map<IReadOnlyList<MemberListItemDto>>(new[] { anna }).Single();
    Check(row.ActiveUntil == current.EndDate && typeof(MemberListItemDto).GetProperty("Email") is null
        && typeof(MemberListItemDto).GetProperty("Subscriptions") is null,
        "DTO списку містить лише потрібні поля: без пошти та історії абонементів");
    var yogaClass = new GroupClass(new ClassTitle("Йога"), "Ірина Савчук", now.AddDays(1), 90, 10, now);
    var yogaBooking = yogaClass.Book(Guid.NewGuid(), now);
    var card = mapper.Map<ClassDetailsDto>(yogaClass);
    Check(card.Title == "Йога" && card.EndsAt == now.AddDays(1).AddMinutes(90) && card.Bookings.Single().MemberId == yogaBooking.MemberId,
        "Заняття -> DTO: обчислюване поле EndsAt і вкладена колекція записів");
}

// --- Валідація команд (FluentValidation) ---
using (var scope = provider.CreateScope())
{
    var sp = scope.ServiceProvider;
    Check(sp.GetService<IValidator<RegisterMemberCommand>>() is not null && sp.GetService<IValidator<BuySubscriptionCommand>>() is not null
        && sp.GetService<IValidator<ScheduleClassCommand>>() is not null && sp.GetService<IValidator<BookClassCommand>>() is not null,
        "Для кожної команди зареєстровано валідатор");

    var register = sp.GetRequiredService<IValidator<RegisterMemberCommand>>();
    Check(register.Validate(new RegisterMemberCommand("Олена Коваль", "olena@example.com")).IsValid, "Коректна команда реєстрації проходить валідацію");
    var errors = register.Validate(new RegisterMemberCommand("", "olena.example.com")).Errors;
    Check(errors.Count == 2 && errors[0].PropertyName == "FullName" && errors[1].ErrorMessage == "Некоректний формат електронної пошти.",
        "Синтаксична валідація: усі помилки команди повертаються разом із назвами полів");

    var buy = sp.GetRequiredService<IValidator<BuySubscriptionCommand>>();
    Check(buy.Validate(new BuySubscriptionCommand("Weekly", null)).Errors.Single().ErrorMessage == "Невідомий тип абонемента. Допустимі: Monthly, Quarterly, Annual."
        && !buy.Validate(new BuySubscriptionCommand("monthly", today.AddDays(-1))).IsValid && buy.Validate(new BuySubscriptionCommand("monthly", null)).IsValid,
        "Семантична валідація: тип абонемента з каталогу, дата початку не в минулому");

    var schedule = sp.GetRequiredService<IValidator<ScheduleClassCommand>>();
    var tomorrow = today.AddDays(1);
    Check(schedule.Validate(new ScheduleClassCommand("Йога", "Ірина Савчук", tomorrow.ToDateTime(new TimeOnly(20, 30)), 90, 10)).IsValid
        && schedule.Validate(new ScheduleClassCommand("Йога", "Ірина Савчук", tomorrow.ToDateTime(new TimeOnly(21, 30)), 60, 10)).Errors.Single().PropertyName == "StartsAt"
        && !schedule.Validate(new ScheduleClassCommand("Йога", "Ірина Савчук", tomorrow.ToDateTime(new TimeOnly(6, 30)), 60, 10)).IsValid,
        "Семантичне правило з двох полів: заняття лише в години роботи клубу (07:00–22:00)");
    var bad = schedule.Validate(new ScheduleClassCommand(" ", "Тренер", now.AddHours(-1), 10, 0)).Errors.Select(e => e.PropertyName).ToArray();
    Check(bad.SequenceEqual(["Title", "DurationMinutes", "Capacity", "StartsAt"]), "Некоректне заняття: помилки назви, тривалості, місткості й дати разом");
}

int Count<T>() where T : IEvent => published.OfType<T>().Count();
try
{
    Guid olenaId, ivanId, classId;
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<FitnessDbContext>().Database.EnsureCreatedAsync();
        var members = sp.GetRequiredService<IMemberService>();
        var classes = sp.GetRequiredService<IClassService>();

        olenaId = (await members.Register(new RegisterMemberCommand("Олена Коваль", "olena@example.com"))).Id;
        ivanId = (await members.Register(new RegisterMemberCommand("Іван Петренко", "ivan@example.com"))).Id;
        Check(Count<MemberRegistered>() == 2 && published.OfType<MemberRegistered>().First().MemberId == olenaId,
            "Подія MemberRegistered опублікована для кожного нового учасника");
        await RejectAsync<ConflictException>(() => members.Register(new RegisterMemberCommand("Інша Олена", "OLENA@example.com")), "Дубль пошти -> конфлікт");
        Check(Count<MemberRegistered>() == 2, "Відхилена реєстрація не породжує подію");

        await members.BuySubscription(olenaId, new BuySubscriptionCommand("monthly", null));
        var purchased = published.OfType<SubscriptionPurchased>().Single();
        Check(purchased.MemberId == olenaId && purchased.EndDate == new DateOnly(2027, 1, 7), "Подія SubscriptionPurchased містить термін дії");
        try { await members.BuySubscription(olenaId, new BuySubscriptionCommand("Weekly", null)); throw new Exception("FAIL: невідомий тип прийнято"); }
        catch (DomainRuleException e)
        {
            Check(e.Message == "Невідомий тип абонемента. Допустимі: Monthly, Quarterly, Annual.", "Невідомий тип абонемента відхилено з тим самим повідомленням");
        }

        var status = sp.GetRequiredService<IMembershipStatus>();
        Check(await status.HasActiveSubscription(olenaId, today, default) && !await status.HasActiveSubscription(ivanId, today, default)
            && !await status.HasActiveSubscription(Guid.NewGuid(), today, default), "SRP: статус абонемента надає окремий MembershipStatusService");

        classId = (await classes.Schedule(new ScheduleClassCommand("Функціональний тренінг", "Андрій Мельник", now.AddDays(1), 60, 2))).Id;
        var booked = await classes.Book(classId, new BookClassCommand(olenaId));
        Check(booked.MemberId == olenaId, "Учасник з абонементом записався (взаємодія контекстів)");
        Check(booked.ClassId == classId && booked.ClassTitle == "Функціональний тренінг" && booked.ClassFreePlaces == 1,
            "Сплющення: ClassId, ClassTitle, ClassFreePlaces заповнено з вкладеного заняття за іменами");
        var bookedEvent = published.OfType<ClassBooked>().Single();
        Check(bookedEvent.ClassId == classId && bookedEvent.MemberId == olenaId && bookedEvent.FreePlaces == 1,
            "Подія ClassBooked опублікована з актуальною кількістю місць");
        await RejectAsync<DomainRuleException>(() => classes.Book(classId, new BookClassCommand(ivanId)), "Учасник без абонемента не може записатися");
        Check(Count<ClassBooked>() == 1, "Відхилений запис не породжує подію");
    }
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        var members = sp.GetRequiredService<IMemberService>();
        var classes = sp.GetRequiredService<IClassService>();
        var notifications = sp.GetRequiredService<INotificationReader>();

        Check((await classes.Get(classId)).Bookings.Select(b => b.MemberId).SequenceEqual([olenaId]), "Запис зберігся після нового DbContext");
        Check((await members.Get(olenaId)).HasActiveSubscription, "Абонемент зберігся в БД");

        // Обробники подій контексту Notifications створили сповіщення
        var texts = (await notifications.ListForMember(olenaId)).Select(n => n.Text).ToArray();
        Check(texts.Length == 3 && texts[0].StartsWith("Вітаємо") && texts[1].Contains("Monthly") && texts[2].Contains("Функціональний тренінг"),
            "Обробники створили 3 сповіщення: вітання, абонемент, запис");
        Check((await notifications.ListForMember(ivanId)).Count == 1, "Учасник без абонемента отримав лише вітання");

        await classes.CancelBooking(classId, olenaId);
        Check(Count<BookingCancelled>() == 1 && (await notifications.ListForMember(olenaId)).Last().Text.Contains("скасовано"),
            "Скасування -> подія BookingCancelled і сповіщення");
        Check(await sp.GetRequiredService<FitnessDbContext>().Set<Booking>().CountAsync() == 0,
            "Скасований запис видалено з БД, а не залишено без заняття");

        await classes.Book(classId, new BookClassCommand(olenaId));
        await RejectAsync<DomainRuleException>(() => classes.Book(classId, new BookClassCommand(olenaId)), "Правила діють після завантаження з БД");
        await RejectAsync<NotFoundException>(() => classes.Get(Guid.NewGuid()), "Відсутнє заняття -> 404");
    }
    // --- Repository + Unit of Work ---
    Member trainee, rival;
    GroupClass pilates;
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        trainee = new Member(new PersonName("Марко Лисенко"), new Email("marko@example.com"), today);
        await sp.GetRequiredService<IMemberRepository>().Add(trainee, default);
        // Без SaveChanges репозиторій нічого не записує: зміни лише відстежуються
        using (var other = provider.CreateScope())
            Check(await other.ServiceProvider.GetRequiredService<IMemberRepository>().GetById(trainee.Id, default) is null,
                "Репозиторій не фіксує зміни сам: без IUnitOfWork їх немає в БД");
        pilates = new GroupClass(new ClassTitle("Пілатес"), "Ірина Савчук", now.AddDays(2), 60, 8, now);
        await sp.GetRequiredService<IGroupClassRepository>().Add(pilates, default);
        await sp.GetRequiredService<IUnitOfWork>().SaveChanges(default);
    }
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        Check(await sp.GetRequiredService<IMemberRepository>().GetById(trainee.Id, default) is not null
            && await sp.GetRequiredService<IGroupClassRepository>().GetById(pilates.Id, default) is not null,
            "Unit of Work зберіг зміни двох репозиторіїв одним викликом");
        Check(await sp.GetRequiredService<IMemberRepository>().IsEmailTaken(new Email("MARKO@example.com"), default),
            "IsEmailTaken знаходить зайняту пошту без урахування регістру");
    }
    using (var scope = provider.CreateScope())
    {
        var sp = scope.ServiceProvider;
        // Друге заняття і учасник з уже зайнятою поштою (минаючи перевірку сценарію) в одній операції
        rival = new Member(new PersonName("Марко Двійник"), new Email("marko@example.com"), today);
        var yoga = new GroupClass(new ClassTitle("Стретчинг"), "Ірина Савчук", now.AddDays(3), 45, 8, now);
        await sp.GetRequiredService<IGroupClassRepository>().Add(yoga, default);
        await sp.GetRequiredService<IMemberRepository>().Add(rival, default);
        await RejectAsync<ConflictException>(() => sp.GetRequiredService<IUnitOfWork>().SaveChanges(default),
            "Порушення унікальності -> ConflictException без витоку винятку EF");
        using var check = provider.CreateScope();
        Check(await check.ServiceProvider.GetRequiredService<IGroupClassRepository>().GetById(yoga.Id, default) is null,
            "Атомарність: через помилку не збережено жодної зміни операції");
    }

    // --- Кешування ---
    using (var scope = provider.CreateScope())
    {
        var classes = scope.ServiceProvider.GetRequiredService<IClassService>();
        var classKey = CachedClassService.ClassKey(pilates.Id);
        Check(classes is CachedClassService, "Сервіс занять підключено через кешувальну обгортку");
        var hits = cache.Hits;
        var firstRead = await classes.Get(pilates.Id);
        var secondRead = await classes.Get(pilates.Id);
        Check(cache.Contains(classKey) && cache.Hits == hits + 1 && secondRead.FreePlaces == firstRead.FreePlaces && secondRead.Title == "Пілатес",
            "Картка заняття: перше читання з БД і запис у кеш, друге — з кешу");
        await classes.List();
        Check(cache.Ttls[classKey] == TimeSpan.FromSeconds(60) && cache.Ttls[CachedClassService.ScheduleKey] == TimeSpan.FromMinutes(5),
            "Записи кешу мають обмежений TTL: картка 60 с, розклад 5 хв");
        await classes.Book(pilates.Id, new BookClassCommand(olenaId));
        Check(!cache.Contains(classKey) && !cache.Contains(CachedClassService.ScheduleKey),
            "Інвалідація: після запису ключі заняття й розкладу видалено з кешу");
        Check((await classes.Get(pilates.Id)).FreePlaces == 7, "Після інвалідації картка читається з БД з актуальною кількістю місць");
        cache.Down = true;
        Check((await classes.Get(pilates.Id)).Bookings.Count == 1 && (await classes.List()).Any(c => c.Id == pilates.Id),
            "Кеш недоступний: розклад і картка читаються з БД (fallback)");
        cache.Down = false;
    }
    // Справжній клієнт Memcached, але сервера на порту 1 немає
    await using (var noServer = new ServiceCollection().AddLogging().AddInfrastructure("Data Source=:memory:", "127.0.0.1", 1).BuildServiceProvider())
    {
        var store = noServer.GetRequiredService<ICacheStore>();
        Check(await store.Get<List<string>>("class:1") is null, "Сервер кешу недоступний: Get повертає null замість винятку");
        var timer = Stopwatch.StartNew();
        await store.Get<List<string>>("class:2");
        await store.Set("class:2", new List<string> { "значення" }, TimeSpan.FromSeconds(10));
        Check(timer.Elapsed < TimeSpan.FromMilliseconds(100), "Після збою кеш не опитується, наступні запити не чекають тайм-аут");
    }

    // Два запити одночасно прочитали заняття з останнім вільним місцем
    await using var first = new FitnessDbContext(options);
    await using var second = new FitnessDbContext(options);
    var firstRepository = new GroupClassRepository(first);
    var secondRepository = new GroupClassRepository(second);
    var copy1 = (await firstRepository.GetById(classId, default))!;
    var copy2 = (await secondRepository.GetById(classId, default))!;
    copy1.Book(Guid.NewGuid(), now);
    copy2.Book(Guid.NewGuid(), now);
    await new EfUnitOfWork(first).SaveChanges(default);
    await RejectAsync<ConflictException>(() => new EfUnitOfWork(second).SaveChanges(default), "Одночасний запис на останнє місце відхилено");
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

// Тип абонемента, якого немає в застосунку: показує розширення без зміни наявного коду (OCP)
sealed class TrialWeekPlan() : MembershipPlan("TrialWeek")
{
    protected override DateOnly CalculateEndDate(DateOnly startDate) => startDate.AddDays(6);
}

// Некоректний нащадок: кінець раніше за початок (порушення LSP, яке ловить базовий клас)
sealed class BrokenPlan() : MembershipPlan("Broken")
{
    protected override DateOnly CalculateEndDate(DateOnly startDate) => startDate.AddDays(-1);
}

// Підставна реалізація відправника сповіщень
sealed class FakeSender : INotificationSender
{
    public List<string> Texts { get; } = [];

    public Task Send(Guid memberId, string text, DateTime createdAt, CancellationToken ct)
    {
        Texts.Add(text);
        return Task.CompletedTask;
    }
}

// Підставний кеш у пам'яті: зберігає JSON, як і Memcached, і рахує влучання
sealed class FakeCache : ICacheStore
{
    private readonly Dictionary<string, string> items = [];
    public Dictionary<string, TimeSpan> Ttls { get; } = [];
    public int Hits { get; private set; }
    public bool Down { get; set; } // імітація недоступного сервера кешу
    public bool Contains(string key) => items.ContainsKey(key);

    public Task<T?> Get<T>(string key) where T : class
    {
        if (Down || !items.TryGetValue(key, out var json)) return Task.FromResult<T?>(null);
        Hits++;
        return Task.FromResult(JsonSerializer.Deserialize<T>(json));
    }

    public Task Set<T>(string key, T value, TimeSpan ttl) where T : class
    {
        if (!Down)
        {
            items[key] = JsonSerializer.Serialize(value);
            Ttls[key] = ttl;
        }
        return Task.CompletedTask;
    }

    public Task Remove(params string[] keys)
    {
        foreach (var key in keys) items.Remove(key);
        return Task.CompletedTask;
    }
}
