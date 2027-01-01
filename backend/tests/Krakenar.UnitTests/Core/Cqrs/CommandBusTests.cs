using Krakenar.Core.Cqrs;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
public class CommandBusTests
{
  private readonly CancellationToken _cancellationToken;

  public CommandBusTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should return the handler result.")]
  public async Task Given_Handler_When_ExecuteAsync_Then_ResultReturned()
  {
    PingCommand command = new("pong");
    using ServiceProvider provider = BuildProvider(new PingCommandHandler());
    CommandBus bus = new(provider);

    string result = await bus.ExecuteAsync(command, _cancellationToken);

    Assert.Equal("pong", result);
  }

  [Fact(DisplayName = "ExecuteAsync: it should execute a unit command.")]
  public async Task Given_UnitHandler_When_ExecuteAsync_Then_UnitReturned()
  {
    using ServiceProvider provider = BuildProvider(unitHandler: new UnitCommandHandler());
    CommandBus bus = new(provider);

    Unit result = await bus.ExecuteAsync(new UnitCommand(), _cancellationToken);

    Assert.Equal(Unit.Value, result);
  }

  [Fact(DisplayName = "ExecuteAsync: it should forward the cancellation token to the handler.")]
  public async Task Given_CancellationToken_When_ExecuteAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    PingCommand command = new("pong");
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    handler.Setup(x => x.HandleAsync(command, cts.Token)).ReturnsAsync("pong");
    using ServiceProvider provider = BuildProvider(handler.Object);
    CommandBus bus = new(provider);

    string result = await bus.ExecuteAsync(command, cts.Token);

    Assert.Equal("pong", result);
    handler.Verify(x => x.HandleAsync(command, cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ExecuteAsync: it should propagate an exception thrown by an asynchronous handler.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_ExceptionPropagated()
  {
    PingCommand command = new("pong");
    InvalidOperationException expected = new("handler failed");
    Mock<ICommandHandler<PingCommand, string>> handler = new();
    handler.Setup(x => x.HandleAsync(command, _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    CommandBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(command, _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "ExecuteAsync: it should propagate a synchronous exception thrown by a handler.")]
  public async Task Given_SynchronousHandlerFailure_When_ExecuteAsync_Then_ExceptionPropagated()
  {
    using ServiceProvider provider = BuildProvider(new ThrowingPingCommandHandler());
    CommandBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Equal("handler failed", exception.Message);
    Assert.IsNotType<TargetInvocationException>(exception);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when no handler is registered.")]
  public async Task Given_NoHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
    CommandBus bus = new(provider);
    PingCommand command = new("pong");

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(command, _cancellationToken));

    Assert.Equal($"Exactly one handler was expected for command of type '{typeof(PingCommand)}', but none was found.", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when many handlers are registered.")]
  public async Task Given_ManyHandlers_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(new PingCommandHandler(), new PingCommandHandler());
    CommandBus bus = new(provider);
    PingCommand command = new("pong");

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(command, _cancellationToken));

    Assert.Equal($"Exactly one handler was expected for command of type '{typeof(PingCommand)}', but 2 were found.", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should ignore handlers registered for another command type.")]
  public async Task Given_OtherCommandHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(unitHandler: new UnitCommandHandler());
    CommandBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Contains("none was found", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when HandleAsync is not a public method.")]
  public async Task Given_ExplicitHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(new ExplicitPingCommandHandler());
    CommandBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when the handler method is missing.")]
  public async Task Given_MissingHandleMethod_When_ExecuteAsync_Then_InvalidOperationException()
  {
    TestableCommandBus bus = new(new ServiceCollection().BuildServiceProvider(), new object());

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when HandleAsync does not return a Task.")]
  public async Task Given_NonTaskHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    TestableCommandBus bus = new(new ServiceCollection().BuildServiceProvider(), new NonTaskPingCommandHandler());

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingCommand("pong"), _cancellationToken));

    Assert.Contains(nameof(Task), exception.Message);
  }

  private static ServiceProvider BuildProvider(params ICommandHandler<PingCommand, string>[] handlers)
    => BuildProvider(handlers, unitHandler: null);

  private static ServiceProvider BuildProvider(ICommandHandler<PingCommand, string>[] handlers, ICommandHandler<UnitCommand, Unit>? unitHandler)
  {
    ServiceCollection services = new();
    foreach (ICommandHandler<PingCommand, string> handler in handlers)
    {
      services.AddSingleton(handler);
    }
    if (unitHandler is not null)
    {
      services.AddSingleton(unitHandler);
    }
    return services.BuildServiceProvider();
  }

  private static ServiceProvider BuildProvider(ICommandHandler<PingCommand, string> handler)
    => BuildProvider([handler]);

  private static ServiceProvider BuildProvider(ICommandHandler<UnitCommand, Unit> unitHandler)
    => BuildProvider([], unitHandler);

  public sealed record PingCommand(string Value) : ICommand<string>;
  public sealed record UnitCommand : ICommand;

  public sealed class PingCommandHandler : ICommandHandler<PingCommand, string>
  {
    public Task<string> HandleAsync(PingCommand command, CancellationToken cancellationToken) => Task.FromResult(command.Value);
  }

  public sealed class UnitCommandHandler : ICommandHandler<UnitCommand, Unit>
  {
    public Task<Unit> HandleAsync(UnitCommand command, CancellationToken cancellationToken) => Unit.CompletedTask;
  }

  public sealed class ThrowingPingCommandHandler : ICommandHandler<PingCommand, string>
  {
    public Task<string> HandleAsync(PingCommand command, CancellationToken cancellationToken)
      => throw new InvalidOperationException("handler failed");
  }

  public sealed class ExplicitPingCommandHandler : ICommandHandler<PingCommand, string>
  {
    Task<string> ICommandHandler<PingCommand, string>.HandleAsync(PingCommand command, CancellationToken cancellationToken)
      => Task.FromResult(command.Value);
  }

  private sealed class NonTaskPingCommandHandler
  {
    public static string HandleAsync(PingCommand command, CancellationToken cancellationToken) => command.Value;
  }

  private sealed class TestableCommandBus : CommandBus
  {
    private readonly object _handler;

    public TestableCommandBus(IServiceProvider serviceProvider, object handler) : base(serviceProvider)
    {
      _handler = handler;
    }

    protected override Task<object> GetHandlerAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
      return Task.FromResult(_handler);
    }
  }
}
