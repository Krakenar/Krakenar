using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;

namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
public class PublishOutboxEventsBackgroundServiceTests : IDisposable
{
  private static readonly Type ServiceType = typeof(IOutboxWorker).Assembly
    .GetType("Krakenar.Infrastructure.Events.PublishOutboxEventsBackgroundService")
    ?? throw new InvalidOperationException("PublishOutboxEventsBackgroundService was not found.");

  private readonly Mock<IOutboxWorker> _worker = new();
  private readonly CapturingLoggerProvider _loggerProvider = new();
  private readonly ServiceProvider _serviceProvider;

  public PublishOutboxEventsBackgroundServiceTests()
  {
    _serviceProvider = BuildProvider(registerWorker: true);
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _loggerProvider.Dispose();
  }

  [Fact(DisplayName = "ExecuteAsync: it should publish outbox events after starting.")]
  public async Task Given_Started_When_ExecuteAsync_Then_OutboxPublished()
  {
    TaskCompletionSource published = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _worker.Setup(x => x.PublishAsync(It.IsAny<CancellationToken>()))
      .Callback(() => published.TrySetResult())
      .Returns(Task.CompletedTask);

    BackgroundService service = CreateService(_serviceProvider);
    await service.StartAsync(CancellationToken.None);
    await published.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    _worker.Verify(x => x.PublishAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
  }

  [Fact(DisplayName = "ExecuteAsync: it should forward the cancellation token to PublishAsync.")]
  public async Task Given_Started_When_ExecuteAsync_Then_CancellationTokenForwarded()
  {
    TaskCompletionSource published = new(TaskCreationOptions.RunContinuationsAsynchronously);
    CancellationToken observed = default;
    _worker.Setup(x => x.PublishAsync(It.IsAny<CancellationToken>()))
      .Callback<CancellationToken>(token =>
      {
        observed = token;
        published.TrySetResult();
      })
      .Returns(Task.CompletedTask);

    BackgroundService service = CreateService(_serviceProvider);
    await service.StartAsync(CancellationToken.None);
    await published.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    Assert.True(observed.CanBeCanceled);
  }

  [Fact(DisplayName = "ExecuteAsync: it should log and keep running when publish throws.")]
  public async Task Given_PublishFailure_When_ExecuteAsync_Then_ErrorLogged()
  {
    InvalidOperationException exception = new("publish failed");
    int calls = 0;
    TaskCompletionSource retried = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _worker.Setup(x => x.PublishAsync(It.IsAny<CancellationToken>()))
      .Returns(() =>
      {
        calls++;
        if (calls == 1)
        {
          throw exception;
        }

        retried.TrySetResult();
        return Task.CompletedTask;
      });

    BackgroundService service = CreateService(_serviceProvider);
    await service.StartAsync(CancellationToken.None);
    await _loggerProvider.WaitForErrorAsync(TimeSpan.FromSeconds(5));
    await retried.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    CapturingLoggerProvider.Entry entry = Assert.Single(_loggerProvider.Errors);
    Assert.Equal("An exception occurred while publishing outbox events.", entry.Message);
    Assert.Same(exception, entry.Exception);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "ExecuteAsync: it should log and keep running when IOutboxWorker is missing.")]
  public async Task Given_MissingWorker_When_ExecuteAsync_Then_ErrorLogged()
  {
    using ServiceProvider provider = BuildProvider(registerWorker: false);
    BackgroundService service = CreateService(provider);

    await service.StartAsync(CancellationToken.None);
    await _loggerProvider.WaitForErrorAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    CapturingLoggerProvider.Entry entry = Assert.Single(_loggerProvider.Errors);
    Assert.Equal("An exception occurred while publishing outbox events.", entry.Message);
    Assert.IsType<InvalidOperationException>(entry.Exception);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "ExecuteAsync: it should stop when publish is cancelled.")]
  public async Task Given_CancelledPublish_When_ExecuteAsync_Then_Stops()
  {
    using CancellationTokenSource cts = new();
    TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _worker.Setup(x => x.PublishAsync(It.IsAny<CancellationToken>()))
      .Returns<CancellationToken>(token =>
      {
        started.TrySetResult();
        cts.Cancel();
        return Task.FromCanceled(token);
      });

    BackgroundService service = CreateService(_serviceProvider);
    await service.StartAsync(cts.Token);
    await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    Assert.True(service.ExecuteTask?.IsCompleted);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register the outbox hosted service.")]
  public void Given_Infrastructure_When_Resolved_Then_OutboxHostedServiceRegistered()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging();
    services.AddKrakenarInfrastructure();
    using ServiceProvider provider = services.BuildServiceProvider();

    Assert.Contains(
      provider.GetServices<IHostedService>(),
      service => service.GetType().Name == "PublishOutboxEventsBackgroundService");
  }

  private ServiceProvider BuildProvider(bool registerWorker)
  {
    ServiceCollection services = new();
    services.AddLogging(builder => builder.AddProvider(_loggerProvider));
    if (registerWorker)
    {
      services.AddScoped<IOutboxWorker>(_ => _worker.Object);
    }
    return services.BuildServiceProvider();
  }

  private static BackgroundService CreateService(IServiceProvider provider)
  {
    ILoggerFactory loggerFactory = provider.GetRequiredService<ILoggerFactory>();
    object logger = Activator.CreateInstance(typeof(Logger<>).MakeGenericType(ServiceType), loggerFactory)
      ?? throw new InvalidOperationException("The outbox hosted-service logger could not be created.");
    IServiceScopeFactory scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
    ConstructorInfo constructor = ServiceType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single();
    return (BackgroundService)constructor.Invoke([logger, scopeFactory]);
  }

  private sealed class CapturingLoggerProvider : ILoggerProvider
  {
    private readonly TaskCompletionSource _error = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<Entry> Errors { get; } = [];

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this, categoryName);

    public Task WaitForErrorAsync(TimeSpan timeout) => _error.Task.WaitAsync(timeout);

    public void Dispose()
    {
    }

    private void Add(Entry entry)
    {
      if (entry.Level == LogLevel.Error)
      {
        lock (Errors)
        {
          Errors.Add(entry);
        }
        _error.TrySetResult();
      }
    }

    internal sealed record Entry(string Category, LogLevel Level, string Message, Exception? Exception);

    private sealed class CapturingLogger : ILogger
    {
      private readonly CapturingLoggerProvider _provider;
      private readonly string _category;

      public CapturingLogger(CapturingLoggerProvider provider, string category)
      {
        _provider = provider;
        _category = category;
      }

      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

      public bool IsEnabled(LogLevel logLevel) => true;

      public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
      {
        _provider.Add(new Entry(_category, logLevel, formatter(state, exception), exception));
      }
    }
  }
}
