using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using ShipmentERP.Application.Common.Exceptions;
using ShipmentERP.Domain.Common;
using Titles = ShipmentERP.API.Middleware.ProblemDetailsConstants.Titles;
using ExtensionKeys = ShipmentERP.API.Middleware.ProblemDetailsConstants.Extensions;
using Details = ShipmentERP.API.Middleware.ProblemDetailsConstants.Details;
using Microsoft.EntityFrameworkCore;

namespace ShipmentERP.API.Middleware;

/// <summary>
/// Turns one kind of exception into problem details. Supporting a new exception type means adding a mapper,
/// not changing <see cref="GlobalExceptionHandler"/> (open/closed principle).
/// </summary>
internal interface IProblemDetailsMapper
{
    bool CanMap(Exception exception);

    ProblemDetails Map(Exception exception);
}

internal abstract class ProblemDetailsMapper<TException> : IProblemDetailsMapper where TException : Exception
{
    public bool CanMap(Exception exception) => exception is TException;

    public ProblemDetails Map(Exception exception) => Map((TException)exception);

    protected abstract ProblemDetails Map(TException exception);

    protected static ProblemDetails Problem(int status, string title, string? detail = null, string? code = null)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (code is not null)
            problem.Extensions[ExtensionKeys.Code] = code;
        return problem;
    }
}

internal sealed class ValidationExceptionMapper : ProblemDetailsMapper<ValidationException>
{
    protected override ProblemDetails Map(ValidationException exception) =>
        new ValidationProblemDetails(
            exception.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = Titles.ValidationFailed
        };
}

internal sealed class BusinessRuleExceptionMapper : ProblemDetailsMapper<BusinessRuleException>
{
    protected override ProblemDetails Map(BusinessRuleException exception) =>
        Problem(StatusCodes.Status422UnprocessableEntity, Titles.BusinessRuleViolated, exception.Message, exception.Code);
}

internal sealed class NotFoundExceptionMapper : ProblemDetailsMapper<NotFoundException>
{
    protected override ProblemDetails Map(NotFoundException exception) =>
        Problem(StatusCodes.Status404NotFound, Titles.NotFound, exception.Message);
}

internal sealed class AuthenticationFailedExceptionMapper : ProblemDetailsMapper<AuthenticationFailedException>
{
    protected override ProblemDetails Map(AuthenticationFailedException exception) =>
        Problem(StatusCodes.Status401Unauthorized, Titles.AuthenticationFailed, exception.Message);
}

internal sealed class ForbiddenAccessExceptionMapper : ProblemDetailsMapper<ForbiddenAccessException>
{
    protected override ProblemDetails Map(ForbiddenAccessException exception) =>
        Problem(StatusCodes.Status403Forbidden, Titles.Forbidden, exception.Message, exception.Code);
}

/// <summary>Optimistic concurrency (e.g. two dispatches of the same stock at once): the losing request gets 409.</summary>
internal sealed class ConcurrencyConflictMapper : ProblemDetailsMapper<DbUpdateConcurrencyException>
{
    protected override ProblemDetails Map(DbUpdateConcurrencyException exception) =>
        Problem(StatusCodes.Status409Conflict, Titles.ConcurrencyConflict, Details.ConcurrencyConflict);
}

internal static class ProblemDetailsMapperRegistration
{
    public static IServiceCollection AddProblemDetailsMappers(this IServiceCollection services)
    {
        services.AddSingleton<IProblemDetailsMapper, ValidationExceptionMapper>();
        services.AddSingleton<IProblemDetailsMapper, BusinessRuleExceptionMapper>();
        services.AddSingleton<IProblemDetailsMapper, ConcurrencyConflictMapper>();
        services.AddSingleton<IProblemDetailsMapper, NotFoundExceptionMapper>();
        services.AddSingleton<IProblemDetailsMapper, AuthenticationFailedExceptionMapper>();
        services.AddSingleton<IProblemDetailsMapper, ForbiddenAccessExceptionMapper>();
        return services;
    }
}
