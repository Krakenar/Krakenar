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

    // FallbackPolicy challenges unmatched requests; restore 404 so unknown URLs stay not found.
    if (!context.Response.HasStarted
      && context.GetEndpoint() is null
      && context.Response.StatusCode == StatusCodes.Status401Unauthorized)
    {
      context.Response.Clear();
      context.Response.StatusCode = StatusCodes.Status404NotFound;
    }

    string basePath = $"/{adminSettings.BasePath.Trim('/')}";

    if (!context.Response.HasStarted
      && context.Response.StatusCode == StatusCodes.Status404NotFound
      && HttpMethods.IsGet(context.Request.Method)
      && !context.Request.Path.StartsWithSegments("/api")
      && !context.Request.Path.StartsWithSegments(basePath))
    {
      string path = UriHelper.GetEncodedPathAndQuery(context.Request);
      context.Response.Redirect($"{basePath}/{path.TrimStart('/')}");
    }
  }
}
