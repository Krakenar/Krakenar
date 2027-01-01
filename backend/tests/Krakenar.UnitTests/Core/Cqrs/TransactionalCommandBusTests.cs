using Krakenar.Core.Cqrs;
using Krakenar.Core.Passwords;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
public class TransactionalCommandBusTests
{
  private readonly CancellationToken _cancellationToken;
  private readonly Mock<ITransactionManager> _transactionManager = new();

  public TransactionalCommandBusTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should commit the transaction and return the handler result.")]
  public async Task Given_HandlerSuccess_When_ExecuteAsync_Then_Committed()
  {
    PingCommand command = new("pong");
    using ServiceProvider provider = BuildProvider(new PingCommandHandler());
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    string result = await bus.ExecuteAsync(command, _cancellationToken);

    Assert.Equal("pong", result);
    _transactionManager.Verify(x => x.BeginAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ExecuteAsync: it should rollback the transaction when the handler fails.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_RolledBack()
  {
    PingCommand command = new("pong");
    InvalidOperationException expected = new("handler failed");
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    handler.Setup(x => x.HandleAsync(command, _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(command, _cancellationToken));

    Assert.Same(expected, exception);
    _transactionManager.Verify(x => x.BeginAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.RollbackAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ExecuteAsync: it should commit the transaction when the handler throws IncorrectOneTimePasswordException.")]
  public async Task Given_IncorrectOneTimePassword_When_ExecuteAsync_Then_Committed()
  {
    PingCommand command = new("pong");
    OneTimePassword oneTimePassword = new(OneTimePasswordId.NewId(null), new FakePassword("hash"));
    IncorrectOneTimePasswordException expected = new(oneTimePassword);
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    handler.Setup(x => x.HandleAsync(command, _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    IncorrectOneTimePasswordException exception = await Assert.ThrowsAsync<IncorrectOneTimePasswordException>(
      () => bus.ExecuteAsync(command, _cancellationToken));

    Assert.Same(expected, exception);
    _transactionManager.Verify(x => x.BeginAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ExecuteAsync: it should rollback the transaction when no handler is registered.")]
  public async Task Given_NoHandler_When_ExecuteAsync_Then_RolledBack()
  {
    using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    _transactionManager.Verify(x => x.BeginAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.RollbackAsync(_cancellationToken), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ExecuteAsync: it should not invoke the handler when the transaction cannot begin.")]
  public async Task Given_BeginFailure_When_ExecuteAsync_Then_HandlerSkipped()
  {
    InvalidOperationException expected = new("A transaction is already active.");
    _transactionManager.Setup(x => x.BeginAsync(_cancellationToken)).ThrowsAsync(expected);
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    using ServiceProvider provider = BuildProvider(handler.Object);
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Same(expected, exception);
    handler.Verify(x => x.HandleAsync(It.IsAny<PingCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    _transactionManager.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
    _transactionManager.Verify(x => x.RollbackAsync(It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "ExecuteAsync: it should forward the cancellation token to the transaction manager.")]
  public async Task Given_CancellationToken_When_ExecuteAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    PingCommand command = new("pong");
    using ServiceProvider provider = BuildProvider(new PingCommandHandler());
    TransactionalCommandBus bus = new(provider, _transactionManager.Object);

    await bus.ExecuteAsync(command, cts.Token);

    _transactionManager.Verify(x => x.BeginAsync(cts.Token), Times.Once);
    _transactionManager.Verify(x => x.CommitAsync(cts.Token), Times.Once);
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
