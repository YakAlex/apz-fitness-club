using FitnessClub.Application.Common;
using FitnessClub.Domain.Common;

namespace FitnessClub.WebApi.Middleware;

// Перетворює винятки Domain/Application на HTTP-відповіді з повідомленням
public sealed class ErrorHandlingMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (ex is DomainRuleException or NotFoundException or ConflictException)
        {
            context.Response.StatusCode = ex switch
            {
                NotFoundException => StatusCodes.Status404NotFound,
                ConflictException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            await context.Response.WriteAsJsonAsync(new { error = ex.Message });
        }
    }
}
