namespace Krakenar.Web.Middlewares;

public sealed class RestoreUnmatchedNotFound
{
  private readonly RequestDelegate _next;

  public RestoreUnmatchedNotFound(RequestDelegate next)
  {
    _next = next;
  }

  public async Task InvokeAsync(HttpContext context)
  {
    await _next(context);

    if (!context.Response.HasStarted && context.GetEndpoint() is null && context.Response.StatusCode == StatusCodes.Status401Unauthorized)
    {
      context.Response.Clear();
      context.Response.StatusCode = StatusCodes.Status404NotFound;
    }
  }
}
