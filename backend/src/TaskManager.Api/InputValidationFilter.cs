using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TaskManager.Domain;

namespace TaskManager.Api;

public sealed class InputValidationFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not InputValidationException exception)
        {
            return;
        }

        var errors = new Dictionary<string, string[]>();
        foreach (var error in exception.Errors)
        {
            errors.Add(error.Key, [error.Value]);
        }

        context.Result = new BadRequestObjectResult(new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest
        });
        context.ExceptionHandled = true;
    }
}
