using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Titles = ShipmentERP.API.Middleware.ProblemDetailsConstants.Titles;
using ExtensionKeys = ShipmentERP.API.Middleware.ProblemDetailsConstants.Extensions;

namespace ShipmentERP.API.Middleware;

/// <summary>
/// Translates exceptions into RFC 7807 problem details using the registered <see cref="IProblemDetailsMapper"/>s.
/// Known business errors are logged as information; anything unmapped is a 500 and logged as an error.
/// </summary>
internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly IEnumerable<IProblemDetailsMapper> _mappers;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService, IEnumerable<IProblemDetailsMapper> mappers, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _mappers = mappers;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var mapper = _mappers.FirstOrDefault(m => m.CanMap(exception));
        var problem = mapper?.Map(exception) ?? new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = Titles.Unexpected
        };

        if (mapper is null)
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        else
            _logger.LogInformation("Request rejected ({Status}): {Message}", problem.Status, exception.Message);

        problem.Extensions[ExtensionKeys.TraceId] = httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = problem.Status!.Value;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
