using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FitnessClub.WebApi.Validation;

// Перевіряє команду валідатором FluentValidation до виклику сценарію
public sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
                continue;
            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (context.HttpContext.RequestServices.GetService(validatorType) is not IValidator validator)
                continue; // для цього типу валідатора немає

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            foreach (var error in result.Errors)
                context.ModelState.AddModelError(JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName), error.ErrorMessage);
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = Problem(context.ModelState); // сценарій не виконується
            return;
        }
        await next();
    }

    // Структурована відповідь 400: {"title": ..., "status": 400, "errors": {"поле": ["повідомлення"]}}
    public static IActionResult Problem(ModelStateDictionary modelState) =>
        new BadRequestObjectResult(new ValidationProblemDetails(modelState)
        {
            Title = "Помилка валідації вхідних даних",
            Status = StatusCodes.Status400BadRequest,
        });
}
