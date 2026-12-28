using Krakenar.Web.Middlewares;
using Microsoft.AspNetCore.Http;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class RestoreUnmatchedNotFoundTests
{
  [Fact(DisplayName = "Unmatched unauthorized responses should be restored to 404 Not Found.")]
  public async Task Given_UnmatchedUnauthorized_When_Invoke_Then_NotFound()
  {
    DefaultHttpContext context = CreateContext();
    context.Response.Headers.WWWAuthenticate = "Bearer";
    RestoreUnmatchedNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = StatusCodes.Status401Unauthorized;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context);

    Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    Assert.False(context.Response.Headers.ContainsKey("WWW-Authenticate"));
  }

  [Fact(DisplayName = "Matched unauthorized responses should stay 401 Unauthorized.")]
  public async Task Given_MatchedUnauthorized_When_Invoke_Then_Unauthorized()
  {
    DefaultHttpContext context = CreateContext();
    context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, EndpointMetadataCollection.Empty, "matched"));
    RestoreUnmatchedNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = StatusCodes.Status401Unauthorized;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context);

    Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
  }

  [Theory(DisplayName = "Unmatched responses other than 401 should stay unchanged.")]
  [InlineData(StatusCodes.Status200OK)]
  [InlineData(StatusCodes.Status404NotFound)]
  public async Task Given_UnmatchedNonUnauthorized_When_Invoke_Then_Unchanged(int statusCode)
  {
    DefaultHttpContext context = CreateContext();
    RestoreUnmatchedNotFound middleware = new(_ =>
    {
      context.Response.StatusCode = statusCode;
      return Task.CompletedTask;
    });

    await middleware.InvokeAsync(context);

    Assert.Equal(statusCode, context.Response.StatusCode);
  }

  private static DefaultHttpContext CreateContext()
  {
    DefaultHttpContext context = new();
    context.Response.Body = new MemoryStream();
    return context;
  }
}
