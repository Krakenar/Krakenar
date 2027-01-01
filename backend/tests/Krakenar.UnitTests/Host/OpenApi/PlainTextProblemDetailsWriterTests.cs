using Krakenar.Host.OpenApi;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Krakenar.Host;

[Trait(Traits.Category, Categories.Unit)]
public class PlainTextProblemDetailsWriterTests
{
  [Fact(DisplayName = "CanWrite: it should accept a plain-text Accept header.")]
  public void Given_PlainTextAccept_When_CanWrite_Then_True()
  {
    PlainTextProblemDetailsWriter writer = new();
    ProblemDetailsContext context = CreateContext();
    context.HttpContext.Request.Headers.Accept = "text/plain";

    Assert.True(writer.CanWrite(context));
  }

  [Fact(DisplayName = "WriteAsync: it should write problem details as plain text.")]
  public async Task Given_ProblemDetails_When_WriteAsync_Then_ResponseWritten()
  {
    PlainTextProblemDetailsWriter writer = new();
    ProblemDetailsContext context = CreateContext();

    await writer.WriteAsync(context);

    context.HttpContext.Response.Body.Position = 0;
    using StreamReader reader = new(context.HttpContext.Response.Body);
    string body = await reader.ReadToEndAsync();
    Assert.Contains("Invalid credentials.", body, StringComparison.Ordinal);
  }

  [Fact(DisplayName = "WriteAsync: it should honor HttpContext.RequestAborted.")]
  public async Task Given_CancelledRequest_When_WriteAsync_Then_OperationCanceledException()
  {
    PlainTextProblemDetailsWriter writer = new();
    ProblemDetailsContext context = CreateContext();
    using CancellationTokenSource cts = new();
    cts.Cancel();
    context.HttpContext.RequestAborted = cts.Token;

    await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writer.WriteAsync(context).AsTask());
  }

  private static ProblemDetailsContext CreateContext()
  {
    DefaultHttpContext httpContext = new();
    httpContext.Response.Body = new MemoryStream();
    return new ProblemDetailsContext
    {
      HttpContext = httpContext,
      ProblemDetails = new ProblemDetails
      {
        Title = "Invalid Credentials",
        Detail = "Invalid credentials.",
        Status = StatusCodes.Status401Unauthorized
      }
    };
  }
}
