using Microsoft.AspNetCore.Diagnostics;

namespace TeamTasks.Api.Errors;

public class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ApiException error)
        {
            return false;
        }

        await Results.Problem(error.Message, statusCode: error.StatusCode, title: error.Title)
            .ExecuteAsync(httpContext);
        return true;
    }
}
