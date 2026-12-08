using FitnessClub.Application;
using FitnessClub.Infrastructure;
using FitnessClub.WebApi.Errors;
using FitnessClub.WebApi.Persistence;

// Точка складання: з'єднує шари
var builder = WebApplication.CreateBuilder(args);

var databasePath = builder.Configuration["FitnessDatabase"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "fitness.db");
builder.Services.AddApplication();
builder.Services.AddInfrastructure($"Data Source={databasePath}");

// Обробка помилок: окремий обробник для кожного типу винятку
builder.Services.AddExceptionHandler<DomainRuleExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
DemoDataSeeder.Seed(app.Services);

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.Run();
