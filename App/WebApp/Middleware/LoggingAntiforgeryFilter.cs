using Infrastructure.Contracts;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApp.Middleware;

/// <summary>
/// <para>An antiforgery filter that only applies to unsafe form HTTP methods and logs token validation failures.</para>
/// NOTE: This is not compatible with the <c>IgnoreAntiforgeryToken</c> attribute.
/// </summary>
/// <param name="antiforgery"></param>
/// <param name="logger"></param>
public sealed class LoggingAntiforgeryFilter(
    IAntiforgery antiforgery,
    IAppLogger<LoggingAntiforgeryFilter> logger
) : IAsyncActionFilter, IOrderedFilter
{
    private static readonly EventId ValidateAntiforgeryEvent = new(3001, "Antiforgery validated");
    private static readonly HashSet<string> SafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "HEAD", "OPTIONS", "TRACE"
    };

    private static TException? FindInnerException<TException>(Exception exception) where TException : Exception
    {
        while (exception != null)
        {
            if (exception is TException tException)
            {
                return tException;
            }

            exception = exception.InnerException!;
        }

        return null;
    }

    public int Order => 0;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var request = http.Request;

        if (SafeMethods.Contains(request.Method))
        {
            await next();
            return;
        }

        try
        {
            // Let ASP.NET do the actual validation
            await antiforgery.ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException exception)
        {
            if (FindInnerException<InvalidDataException>(exception) is not null ||
                FindInnerException<BadHttpRequestException>(exception) is not null
            )
            {
                logger.LogWarning(
                    ValidateAntiforgeryEvent,
                    EventOutcome.Failure,
                    "Request body could not be parsed during antiforgery validation."
                );
                throw; // Preserve the original exception and stack.
            }

            var endpoint = http.GetEndpoint()?.DisplayName;
            var origin = request.Headers.Origin.ToString();
            var referer = request.Headers.Referer.ToString();

            // We do NOT log the cookie / token. Just some details (that can easily be faked).
            logger.LogWarning(
                ValidateAntiforgeryEvent,
                EventOutcome.Failure,
                "Antiforgery validation failed, origin: {Origin}, referer: {Referer}, endpoint: {Endpoint}",
                origin, referer, endpoint
            );

            context.Result = new RedirectToActionResult(
                actionName: "AntiforgeryError",
                controllerName: "Error",
                null
            );

            return;
        }

        await next();
    }
}
