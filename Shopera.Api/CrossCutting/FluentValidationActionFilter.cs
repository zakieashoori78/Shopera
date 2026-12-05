using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Shopera.Api.CrossCutting;

/// <summary>Runs registered FluentValidation validators for action-bound request models.</summary>
public sealed class FluentValidationActionFilter(IServiceProvider serviceProvider) : IAsyncActionFilter
{
    private static readonly MethodInfo ValidateMethod = typeof(FluentValidationActionFilter)
        .GetMethod(nameof(ValidateArgumentAsync), BindingFlags.Static | BindingFlags.NonPublic)!;

    public async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var failures = new List<ValidationFailure>();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
                continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (serviceProvider.GetService(validatorType) is not object validator)
                continue;

            var method = ValidateMethod.MakeGenericMethod(argument.GetType());
            var task = (Task<List<ValidationFailure>>)method.Invoke(null, [validator, argument, context.HttpContext.RequestAborted])!;
            failures.AddRange(await task);
        }

        if (failures.Count > 0)
        {
            var errors = failures
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Instance = context.HttpContext.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            if (context.HttpContext.Request.Headers.TryGetValue("X-Correlation-ID", out var correlationId))
                problem.Extensions["correlationId"] = correlationId.ToString();
            context.Result = new BadRequestObjectResult(problem);
            return;
        }

        await next();
    }

    private static async Task<List<ValidationFailure>> ValidateArgumentAsync<T>(
        IValidator<T> validator,
        object argument,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync((T)argument, cancellationToken);
        return result.Errors;
    }
}
