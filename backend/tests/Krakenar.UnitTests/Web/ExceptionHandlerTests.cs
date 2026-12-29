using Krakenar.Core;
using Krakenar.Web.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Krakenar.Web;

[Trait(Traits.Category, Categories.Unit)]
public class ExceptionHandlerTests
{
  [Fact(DisplayName = "TryHandleAsync: it should log an unexpected exception when ExposeErrorDetail is true.")]
  public async Task Given_UnexpectedExceptionAndErrorDetail_When_TryHandleAsync_Then_LoggedAsError()
  {
    InvalidOperationException exception = new("The realm has no default language.");
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: true, logger);
    DefaultHttpContext context = CreateContext();

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
    LogEntry entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Error, entry.Level);
    Assert.Same(exception, entry.Exception);
    Assert.Contains("GET", entry.Message);
    Assert.Contains("/api/languages/default", entry.Message);
  }

  [Fact(DisplayName = "TryHandleAsync: it should leave an unexpected exception unhandled when ExposeErrorDetail is false.")]
  public async Task Given_UnexpectedExceptionWithoutErrorDetail_When_TryHandleAsync_Then_NotHandledAndNotLogged()
  {
    InvalidOperationException exception = new("The realm has no default language.");
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, logger);
    DefaultHttpContext context = CreateContext();

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.False(handled);
    Assert.Empty(logger.Entries);
  }

  [Fact(DisplayName = "TryHandleAsync: it should log a mapped exception.")]
  public async Task Given_MappedException_When_TryHandleAsync_Then_LoggedAsWarning()
  {
    EntityNotFoundException exception = new(realmId: null, "Realm", Guid.NewGuid().ToString(), "Id");
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, logger);
    DefaultHttpContext context = CreateContext();

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    LogEntry entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Warning, entry.Level);
    Assert.Same(exception, entry.Exception);
    Assert.Contains("GET", entry.Message);
    Assert.Contains("/api/languages/default", entry.Message);
  }

  private static ExceptionHandler CreateHandler(bool exposeErrorDetail, ILogger<ExceptionHandler> logger)
  {
    ServiceCollection services = new();
    services.AddLogging();
    services.AddControllers();
    services.AddProblemDetails();
    ServiceProvider provider = services.BuildServiceProvider();

    return new ExceptionHandler(
      new AdminSettings { ExposeErrorDetail = exposeErrorDetail },
      logger,
      provider.GetRequiredService<ProblemDetailsFactory>(),
      provider.GetRequiredService<IProblemDetailsService>());
  }

  private static DefaultHttpContext CreateContext()
  {
    DefaultHttpContext context = new();
    context.Request.Method = HttpMethods.Get;
    context.Request.Path = "/api/languages/default";
    context.Response.Body = new MemoryStream();
    return context;
  }

  private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

  private sealed class CollectingLogger : ILogger<ExceptionHandler>
  {
    public List<LogEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
      Entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
    }
  }
}
