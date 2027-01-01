using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class CommandBusTelemetryTests
{
  private readonly CancellationToken _cancellationToken;

  public CommandBusTelemetryTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should emit a command span with CQRS tags.")]
  public async Task Given_Handler_When_ExecuteAsync_Then_CommandSpanEmitted()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = BuildProvider(new PingCommandHandler());
    CommandBus bus = new(provider);

    await bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken);

    Activity activity = collector.Single(nameof(PingCommand));
    Assert.Equal("command", activity.GetTagItem("krakenar.cqrs.type"));
    Assert.Equal(nameof(PingCommand), activity.GetTagItem("krakenar.cqrs.name"));
    Assert.Equal(ActivityStatusCode.Unset, activity.Status);
  }

  [Fact(DisplayName = "ExecuteAsync: it should mark the command span as failed when no handler is registered.")]
  public async Task Given_MissingHandler_When_ExecuteAsync_Then_CommandSpanFailed()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
    CommandBus bus = new(provider);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Activity activity = collector.Single(nameof(PingCommand));
    Assert.Equal(ActivityStatusCode.Error, activity.Status);
    Assert.Contains("none was found", activity.StatusDescription);
  }

  [Fact(DisplayName = "ExecuteAsync: it should mark the command span as failed when the handler throws.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_CommandSpanFailed()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = BuildProvider(new ThrowingPingCommandHandler());
    CommandBus bus = new(provider);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Activity activity = collector.Single(nameof(PingCommand));
    Assert.Equal(ActivityStatusCode.Error, activity.Status);
    Assert.Equal("handler failed", activity.StatusDescription);
  }

  private static ServiceProvider BuildProvider(ICommandHandler<PingCommand, string> handler)
  {
    ServiceCollection services = new();
    services.AddSingleton(handler);
    return services.BuildServiceProvider();
  }

  public sealed record PingCommand(string Value) : ICommand<string>;

  public sealed class PingCommandHandler : ICommandHandler<PingCommand, string>
  {
    public Task<string> HandleAsync(PingCommand command, CancellationToken cancellationToken) => Task.FromResult(command.Value);
  }

  public sealed class ThrowingPingCommandHandler : ICommandHandler<PingCommand, string>
  {
    public Task<string> HandleAsync(PingCommand command, CancellationToken cancellationToken)
      => throw new InvalidOperationException("handler failed");
  }
}
