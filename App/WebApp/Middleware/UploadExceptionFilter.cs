using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebApp.Middleware;

public class UploadExceptionFilter : IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next
    )
    {
        try
        {
            await next();
        }
        // NOTE: This is specifically for Upload
        catch (InvalidDataException exception)
        {
            // Only handle multipart/form parsing errors.
            // Avoid swallowing unrelated InvalidDataExceptions.
            if (!context.HttpContext.Request.HasFormContentType)
                throw;

            context.ModelState.AddModelError(
                "File",
                "One or more uploaded files exceed the maximum allowed size."
            );

            context.Result = new ViewResult
            {
                ViewName = "Upload",
            };
        }
    }
}
