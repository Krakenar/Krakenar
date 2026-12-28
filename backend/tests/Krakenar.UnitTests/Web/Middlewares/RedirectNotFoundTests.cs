using Krakenar.Web.Middlewares;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RedirectNotFoundTests
{
  private readonly AdminSettings _adminSettings = new() { BasePath = "admin" };

  [Fact(DisplayName = "GET 404 responses outside API and admin should redirect to the frontend app.")]
  public async Task Given_NotFoundGet_When_Invoke_Then_Redirected()
  {
    DefaultHttpContext context = CreateContext("/missing", HttpMethods.Get, "?foo=bar");
    RedirectNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = StatusCodes.Status404NotFound;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context, _adminSettings);

    Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
    Assert.Equal("/admin/missing?foo=bar", context.Response.Headers.Location.ToString());
  }

  [Fact(DisplayName = "API 404 responses should not be redirected.")]
  public async Task Given_ApiNotFound_When_Invoke_Then_NotRedirected()
  {
    DefaultHttpContext context = CreateContext("/api/missing", HttpMethods.Get);
    RedirectNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = StatusCodes.Status404NotFound;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context, _adminSettings);

    Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    Assert.False(context.Response.Headers.ContainsKey("Location"));
  }

  [Fact(DisplayName = "Unauthorized responses should not be redirected.")]
  public async Task Given_Unauthorized_When_Invoke_Then_NotRedirected()
  {
    DefaultHttpContext context = CreateContext("/missing", HttpMethods.Get);
    RedirectNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = StatusCodes.Status401Unauthorized;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context, _adminSettings);

    Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    Assert.False(context.Response.Headers.ContainsKey("Location"));
  }

  private static DefaultHttpContext CreateContext(string path, string method, string queryString = "")
  {
    DefaultHttpContext context = new();
    context.Request.Path = path;
    context.Request.Method = method;
    context.Request.QueryString = new QueryString(queryString);
    context.Response.Body = new MemoryStream();
    return context;
  }
}
