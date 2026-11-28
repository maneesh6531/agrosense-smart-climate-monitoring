using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Core.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ClimateMonitoringSystem.Filters;

public class HandleInvalidAntiforgeryFilter : IAlwaysRunResultFilter
{
    private readonly ILogger<HandleInvalidAntiforgeryFilter> _logger;

    public HandleInvalidAntiforgeryFilter(ILogger<HandleInvalidAntiforgeryFilter> logger)
    {
        _logger = logger;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not IAntiforgeryValidationFailedResult)
        {
            return;
        }

        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        _logger.LogWarning("Antiforgery token validation failed for {Path}; refreshing form session.", path);

        if (path.StartsWith("/Account/Register", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new RedirectToActionResult("Register", "Account", new { expired = true });
            return;
        }

        context.Result = new RedirectToActionResult("Login", "Account", new { expired = true });
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
