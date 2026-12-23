using Krakenar.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;

namespace Krakenar.Infrastructure.Tokens;

[Trait(Traits.Category, Categories.Unit)]
public class PurgeTokenBlacklistBackgroundServiceTests : IDisposable
{
  private readonly Mock<ITokenBlacklist> _blacklist = new();
  private readonly CapturingLoggerProvider _loggerProvider = new();
  private readonly ServiceProvider _serviceProvider;

  public PurgeTokenBlacklistBackgroundServiceTests()
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging(builder => builder.AddProvider(_loggerProvider));
    services.AddKrakenarInfrastructure();
    services.AddScoped<ITokenBlacklist>(_ => _blacklist.Object);
    _serviceProvider = services.BuildServiceProvider();
  }

  public void Dispose()
  {
    _serviceProvider.Dispose();
    _loggerProvider.Dispose();
  }

  [Fact(DisplayName = "ExecuteAsync: it should purge the token blacklist after starting.")]
  public async Task Given_Started_When_ExecuteAsync_Then_BlacklistPurged()
  {
    TaskCompletionSource purged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _blacklist.Setup(x => x.PurgeAsync(It.IsAny<CancellationToken>()))
      .Callback(() => purged.TrySetResult())
      .Returns(Task.CompletedTask);

    BackgroundService service = GetPurgeService();
    await service.StartAsync(CancellationToken.None);
    await purged.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    _blacklist.Verify(x => x.PurgeAsync(It.IsAny<CancellationToken>()), Times.Once);
  }

  [Fact(DisplayName = "ExecuteAsync: it should forward the cancellation token to PurgeAsync.")]
  public async Task Given_Started_When_ExecuteAsync_Then_CancellationTokenForwarded()
  {
    TaskCompletionSource purged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    CancellationToken observed = default;
    _blacklist.Setup(x => x.PurgeAsync(It.IsAny<CancellationToken>()))
      .Callback<CancellationToken>(token =>
      {
        observed = token;
        purged.TrySetResult();
      })
      .Returns(Task.CompletedTask);

    BackgroundService service = GetPurgeService();
    await service.StartAsync(CancellationToken.None);
    await purged.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    Assert.True(observed.CanBeCanceled);
  }

  [Fact(DisplayName = "ExecuteAsync: it should log and keep running when purge throws.")]
  public async Task Given_PurgeFailure_When_ExecuteAsync_Then_ErrorLogged()
  {
    InvalidOperationException exception = new("purge failed");
    _blacklist.Setup(x => x.PurgeAsync(It.IsAny<CancellationToken>())).ThrowsAsync(exception);

    BackgroundService service = GetPurgeService();
    await service.StartAsync(CancellationToken.None);
    await _loggerProvider.WaitForErrorAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    CapturingLoggerProvider.Entry entry = Assert.Single(_loggerProvider.Errors);
    Assert.Equal("An exception occurred while purging the token blacklist.", entry.Message);
    Assert.Same(exception, entry.Exception);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "ExecuteAsync: it should log and keep running when ITokenBlacklist is missing.")]
  public async Task Given_MissingBlacklist_When_ExecuteAsync_Then_ErrorLogged()
  {
    using ServiceProvider provider = BuildProvider(registerBlacklist: false);
    BackgroundService service = GetPurgeService(provider);

    await service.StartAsync(CancellationToken.None);
    await _loggerProvider.WaitForErrorAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    CapturingLoggerProvider.Entry entry = Assert.Single(_loggerProvider.Errors);
    Assert.Equal("An exception occurred while purging the token blacklist.", entry.Message);
    Assert.IsType<InvalidOperationException>(entry.Exception);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "ExecuteAsync: it should stop when purge is cancelled.")]
  public async Task Given_CancelledPurge_When_ExecuteAsync_Then_Stops()
  {
    using CancellationTokenSource cts = new();
    TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    _blacklist.Setup(x => x.PurgeAsync(It.IsAny<CancellationToken>()))
      .Returns<CancellationToken>(token =>
      {
        started.TrySetResult();
        cts.Cancel();
        return Task.FromCanceled(token);
      });

    BackgroundService service = GetPurgeService();
    await service.StartAsync(cts.Token);
    await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
    await service.StopAsync(CancellationToken.None);

    Assert.True(service.ExecuteTask?.IsCompleted);
    Assert.False(service.ExecuteTask?.IsFaulted);
  }

  [Fact(DisplayName = "AddKrakenarInfrastructure: it should register the purge hosted service.")]
  public void Given_Infrastructure_When_Resolved_Then_PurgeHostedServiceRegistered()
  {
    Assert.Contains(
      _serviceProvider.GetServices<IHostedService>(),
      service => service.GetType().Name == "PurgeTokenBlacklistBackgroundService");
  }

  private BackgroundService GetPurgeService() => GetPurgeService(_serviceProvider);

  private static BackgroundService GetPurgeService(IServiceProvider provider)
  {
    IHostedService hosted = provider.GetServices<IHostedService>()
      .Single(service => service.GetType().Name == "PurgeTokenBlacklistBackgroundService");
    return (BackgroundService)hosted;
  }

  private ServiceProvider BuildProvider(bool registerBlacklist)
  {
    IConfiguration configuration = new ConfigurationBuilder()
      .AddInMemoryCollection(new Dictionary<string, string?>
      {
        ["Encryption:Key"] = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA="
      })
      .Build();

    ServiceCollection services = new();
    services.AddSingleton(configuration);
    services.AddLogging(builder => builder.AddProvider(_loggerProvider));
    services.AddKrakenarInfrastructure();
    if (registerBlacklist)
    {
      services.AddScoped<ITokenBlacklist>(_ => _blacklist.Object);
    }
    return services.BuildServiceProvider();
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
