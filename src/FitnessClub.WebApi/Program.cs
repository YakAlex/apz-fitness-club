using FitnessClub.Application;
using FitnessClub.Infrastructure;
using FitnessClub.WebApi.Errors;
using FitnessClub.WebApi.Persistence;
using FitnessClub.WebApi.Validation;

// Точка складання: з'єднує шари
var builder = WebApplication.CreateBuilder(args);

// Перевірка реєстрацій DI під час запуску
builder.Host.UseDefaultServiceProvider(o =>
{
    o.ValidateOnBuild = true;
    o.ValidateScopes = true;
});

var databasePath = builder.Configuration["FitnessDatabase"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "fitness.db");
builder.Services.AddApplication();
builder.Services.AddInfrastructure($"Data Source={databasePath}");
builder.Services.AddScoped<DemoDataSeeder>();

// Обробка помилок: окремий обробник для кожного типу винятку
builder.Services.AddExceptionHandler<DomainRuleExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<ConflictExceptionHandler>();
builder.Services.AddProblemDetails();

// Кожна команда перевіряється валідатором до виконання сценарію
builder.Services.AddControllers(o => o.Filters.Add<ValidationFilter>())
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = c => ValidationFilter.Problem(c.ModelState));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Перевірка конфігурації AutoMapper під час запуску
app.Services.GetRequiredService<AutoMapper.IConfigurationProvider>().AssertConfigurationIsValid();

using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().Seed();

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.Run();
