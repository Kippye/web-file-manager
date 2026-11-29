using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WebApp.Controllers;
using WebApp.Models;

namespace WebApp.Middleware;

public class UploadExceptionFilter : IExceptionFilter
{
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

    public int Order => int.MinValue;

    public void OnException(ExceptionContext context)
    {
        HttpContext http = context.HttpContext;
        Exception exception = context.Exception;

        var invalidDataException = FindInnerException<InvalidDataException>(exception);
        var badHttpRequestException = FindInnerException<BadHttpRequestException>(exception);

        if (badHttpRequestException?.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            if (http.Response.HasStarted)
            {
                return;
            }

            context.ExceptionHandled = true;
            http.Response.Clear();

            context.Result = new RedirectToActionResult(
                actionName: "Index",
                controllerName: "Error",
                new ErrorViewModel
                {
                    Message = "Request too large",
                    Details = "Your request exceeded the size limit."
                }
            );
            return;
        }
        if (invalidDataException is not null)
        {
            if (http.Response.HasStarted)
            {
                return;
            }

            context.ExceptionHandled = true;
            // TEMP HACK otherwise it shows the exception message too
            context.ModelState.Clear();

            context.ModelState.AddModelError(
                "File",
                $"One or more uploaded files exceed the maximum size of {LongFileSizeExtensions.AsFileSize(FilesController.MAX_MULTIPART_SIZE)}."
            );

            context.Result = new ViewResult
            {
                ViewName = "Upload",
            };
            return;
        }
    }
}
