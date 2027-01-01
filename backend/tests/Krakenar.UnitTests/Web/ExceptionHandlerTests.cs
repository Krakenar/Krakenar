using FluentValidation;
using FluentValidation.Results;
using Krakenar.Client;
using Krakenar.Contracts;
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
  private static readonly JsonSerializerOptions CamelCaseOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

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

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(context);
    Assert.Equal("Invalid Operation", problemDetails.Title);
    Assert.Equal(exception.Message, problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("InvalidOperation", problemDetails.Error.Code);
    Assert.Equal(exception.Message, problemDetails.Error.Message);
  }

  [Fact(DisplayName = "TryHandleAsync: it should return a generic 500 when ExposeErrorDetail is false.")]
  public async Task Given_UnexpectedExceptionWithoutErrorDetail_When_TryHandleAsync_Then_GenericInternalServerError()
  {
    InvalidOperationException exception = new("The realm has no default language.");
    exception.Data["RealmId"] = Guid.NewGuid();
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, logger);
    DefaultHttpContext context = CreateContext();

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
    LogEntry entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Error, entry.Level);
    Assert.Same(exception, entry.Exception);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(context);
    Assert.Equal("Internal Server Error", problemDetails.Title);
    Assert.Equal("An unexpected error occurred.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("InternalServerError", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    Assert.Empty(problemDetails.Error.Data);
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

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(context);
    Assert.Equal("Entity Not Found", problemDetails.Title);
    Assert.Equal(exception.Message, problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("EntityNotFound", problemDetails.Error.Code);
    Assert.Equal("Realm", GetDataString(problemDetails.Error, "EntityType"));
  }

  [Fact(DisplayName = "TryHandleAsync: it should return validation failures in error data.")]
  public async Task Given_ValidationException_When_TryHandleAsync_Then_ValidationError()
  {
    ValidationException exception = new([new ValidationFailure("UniqueName", "The unique name is not valid.")]);
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, logger);
    DefaultHttpContext context = CreateContext();

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    LogEntry entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Warning, entry.Level);
    Assert.Same(exception, entry.Exception);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(context);
    Assert.Equal("Validation", problemDetails.Title);
    Assert.Equal("Validation failed.", problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal("Validation", problemDetails.Error.Code);
    Assert.Equal(problemDetails.Detail, problemDetails.Error.Message);
    Assert.True(problemDetails.Error.Data.ContainsKey("Failures"));
  }

  [Fact(DisplayName = "TryHandleAsync: it should return the BadHttpRequestException status code.")]
  public async Task Given_BadHttpRequestException_When_TryHandleAsync_Then_PayloadTooLarge()
  {
    BadHttpRequestException exception = new("Request body too large.", StatusCodes.Status413PayloadTooLarge);
    CollectingLogger logger = new();
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, logger);
    DefaultHttpContext context = CreateContext();
    context.Request.Method = HttpMethods.Post;
    context.Request.Path = "/api/templates";

    bool handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

    Assert.True(handled);
    Assert.Equal(StatusCodes.Status413PayloadTooLarge, context.Response.StatusCode);
    LogEntry entry = Assert.Single(logger.Entries);
    Assert.Equal(LogLevel.Warning, entry.Level);
    Assert.Same(exception, entry.Exception);

    ProblemDetails problemDetails = await ReadProblemDetailsAsync(context);
    Assert.Equal((int)HttpStatusCode.RequestEntityTooLarge, problemDetails.Status);
    Assert.Equal(exception.Message, problemDetails.Detail);
    Assert.NotNull(problemDetails.Error);
    Assert.Equal(exception.Message, problemDetails.Error.Message);
  }

  [Fact(DisplayName = "TryHandleAsync: it should honor a cancelled token before writing the response.")]
  public async Task Given_CancelledToken_When_TryHandleAsync_Then_OperationCanceledException()
  {
    ExceptionHandler handler = CreateHandler(exposeErrorDetail: false, new CollectingLogger());
    DefaultHttpContext context = CreateContext();
    using CancellationTokenSource cts = new();
    cts.Cancel();

    await Assert.ThrowsAnyAsync<OperationCanceledException>(
      () => handler.TryHandleAsync(context, new InvalidOperationException("cancelled"), cts.Token).AsTask());
    Assert.Equal(0, context.Response.Body.Length);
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

  private static string? GetDataString(ErrorDto error, string key)
  {
    if (!error.Data.TryGetValue(key, out object? value) || value is null)
    {
      return null;
    }
    if (value is JsonElement element)
    {
      return element.ValueKind == JsonValueKind.String ? element.GetString() : element.ToString();
    }
    return value.ToString();
  }

  private static async Task<ProblemDetails> ReadProblemDetailsAsync(HttpContext context)
  {
    context.Response.Body.Position = 0;
    ProblemDetails? problemDetails = await JsonSerializer.DeserializeAsync<ProblemDetails>(context.Response.Body, CamelCaseOptions);
    Assert.NotNull(problemDetails);
    return problemDetails;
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
