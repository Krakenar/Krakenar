using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;

namespace Krakenar.Web.Middlewares;

public sealed class RedirectNotFound
{
  private readonly RequestDelegate _next;

  public RedirectNotFound(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context, IOptions<AdminSettings> adminSettings)
  {
    await _next(context);

    if (context.Response.StatusCode == StatusCodes.Status404NotFound && !context.Request.Path.StartsWithSegments("/api"))
    {
      context.Response.Redirect($"/{adminSettings.Value.BasePath}/{UriHelper.GetEncodedPathAndQuery(context.Request).Trim('/')}");
    }
  }
}
