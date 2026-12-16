using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http.Extensions;

namespace Krakenar.Web.Middlewares;

public sealed class RedirectNotFound
{
  private readonly RequestDelegate _next;

  public RedirectNotFound(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context, AdminSettings adminSettings)
  {
    await _next(context);

    if (context.Response.StatusCode == StatusCodes.Status404NotFound && !context.Request.Path.StartsWithSegments("/api"))
    {
      context.Response.Redirect($"/{adminSettings.BasePath}/{UriHelper.GetEncodedPathAndQuery(context.Request).Trim('/')}");
    }
  }
}
