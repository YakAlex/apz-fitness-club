using FitnessClub.Application.Membership;
using FitnessClub.Application.Training;
using FitnessClub.Domain.Membership;
using FitnessClub.Domain.Training;
using FitnessClub.Infrastructure.Integration;
using FitnessClub.Infrastructure.Persistence;
using FitnessClub.WebApi.Middleware;
using Microsoft.EntityFrameworkCore;

// Точка складання: з'єднує шари
var builder = WebApplication.CreateBuilder(args);

var databasePath = builder.Configuration["FitnessDatabase"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "fitness.db");
builder.Services.AddDbContext<FitnessDbContext>(o => o.UseSqlite($"Data Source={databasePath}"));
builder.Services.AddSingleton(TimeProvider.System);

// Контекст Membership
builder.Services.AddScoped<IMemberStore, SqliteMemberStore>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<IMembershipStatus>(sp => sp.GetRequiredService<MemberService>());

// Контекст Training
builder.Services.AddScoped<IClassStore, SqliteClassStore>();
builder.Services.AddScoped<IMembershipGateway, MembershipGateway>();
builder.Services.AddScoped<ClassService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Створення БД і початкові дані для демонстрації
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FitnessDbContext>();
    db.Database.EnsureCreated();
    if (!db.Members.Any())
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var olena = new Member(new PersonName("Олена Коваль"), new Email("olena.koval@example.com"), today);
        olena.BuySubscription(MembershipPlan.Monthly, today, today);
        var ivan = new Member(new PersonName("Іван Петренко"), new Email("ivan.petrenko@example.com"), today);
        db.Members.AddRange(olena, ivan);
        db.Classes.AddRange(
            new GroupClass(new ClassTitle("Функціональний тренінг"), "Андрій Мельник", today.AddDays(1).ToDateTime(new TimeOnly(18, 0)), 60, 2, now),
            new GroupClass(new ClassTitle("Йога для початківців"), "Марія Бондар", today.AddDays(2).ToDateTime(new TimeOnly(9, 0)), 75, 10, now));
        db.SaveChanges();
    }
}

app.UseMiddleware<ErrorHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.Run();
