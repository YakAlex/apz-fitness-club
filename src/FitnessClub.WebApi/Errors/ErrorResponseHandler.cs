using Microsoft.AspNetCore.Diagnostics;

namespace FitnessClub.WebApi.Errors;

// Перетворює виняток типу TException на відповідь {"error": "..."}
public abstract class ErrorResponseHandler<TException>(int statusCode) : IExceptionHandler
    where TException : Exception
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not TException)
            return false; // не наш виняток — його обробить інший обробник

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { error = exception.Message }, ct);
        return true;
    }
}
