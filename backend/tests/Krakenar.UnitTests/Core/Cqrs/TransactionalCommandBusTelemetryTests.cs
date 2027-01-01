using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class TransactionalCommandBusTelemetryTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<ITransactionManager> _transactionManager = new();

  public TransactionalCommandBusTelemetryTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should emit a single command span covering the transaction.")]
  public async Task Given_Handler_When_ExecuteAsync_Then_SingleCommandSpanEmitted()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = BuildProvider(new PingCommandHandler());
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    await bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken);

    Activity activity = collector.Single(nameof(PingCommand));
    Assert.Equal("command", activity.GetTagItem("krakenar.cqrs.type"));
    Assert.Equal(nameof(PingCommand), activity.GetTagItem("krakenar.cqrs.name"));
    _transactionManager.Verify(x => x.BeginAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(_cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "ExecuteAsync: it should mark the command span as failed when the handler throws.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_CommandSpanFailed()
  {
    using ActivityCollector collector = new();
    InvalidOperationException expected = new("handler failed");
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    handler.Setup(x => x.HandleAsync(It.IsAny<PingCommand>(), _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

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
}
