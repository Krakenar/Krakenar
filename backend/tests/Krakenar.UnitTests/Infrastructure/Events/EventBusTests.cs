using Krakenar.Core;
using Krakenar.Core.Roles.Events;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
public class EventBusTests
{
  private readonly CancellationToken _cancellationToken = default;

  [Fact(DisplayName = "PublishAsync: it should complete when no handler is registered.")]
  public async Task Given_NoHandler_When_PublishAsync_Then_Completed()
  {
    using ServiceProvider provider = BuildProvider();
    EventBus bus = new(provider);

    await bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken);
  }

  [Fact(DisplayName = "PublishAsync: it should invoke the registered handler.")]
  public async Task Given_Handler_When_PublishAsync_Then_HandlerInvoked()
  {
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, _cancellationToken)).Returns(Task.CompletedTask);
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(@event, eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken);

    handler.Verify(x => x.HandleAsync(@event, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "PublishAsync: it should invoke every registered handler.")]
  public async Task Given_MultipleHandlers_When_PublishAsync_Then_EachInvoked()
  {
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> first = new();
    Mock<IEventHandler<RoleDeleted>> second = new();
    first.Setup(x => x.HandleAsync(@event, _cancellationToken)).Returns(Task.CompletedTask);
    second.Setup(x => x.HandleAsync(@event, _cancellationToken)).Returns(Task.CompletedTask);
    using ServiceProvider provider = BuildProvider(first.Object, second.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(@event, eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken);

    first.Verify(x => x.HandleAsync(@event, _cancellationToken), Times.Once);
    second.Verify(x => x.HandleAsync(@event, _cancellationToken), Times.Once);
  }

  [Fact(DisplayName = "PublishAsync: it should ignore handlers registered for another event type.")]
  public async Task Given_OtherEventHandler_When_PublishAsync_Then_HandlerIgnored()
  {
    Mock<IEventHandler<RoleCreated>> other = new();
    using ServiceProvider provider = BuildProvider(roleCreatedHandler: other.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken);

    other.Verify(x => x.HandleAsync(It.IsAny<RoleCreated>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "PublishAsync: it should forward the cancellation token to the handler.")]
  public async Task Given_CancellationToken_When_PublishAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, cts.Token)).Returns(Task.CompletedTask);
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(@event, eventId: null, id: null, linkedContext: null, cancellationToken: cts.Token);

    handler.Verify(x => x.HandleAsync(@event, cts.Token), Times.Once);
  }

  [Fact(DisplayName = "PublishAsync: it should propagate an exception thrown by a handler.")]
  public async Task Given_HandlerFailure_When_PublishAsync_Then_ExceptionPropagated()
  {
    RoleDeleted @event = new();
    InvalidOperationException expected = new("handler failed");
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.PublishAsync(@event, eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "PublishAsync: it should propagate a synchronous exception thrown by a handler.")]
  public async Task Given_SynchronousHandlerFailure_When_PublishAsync_Then_ExceptionPropagated()
  {
    using ServiceProvider provider = BuildProvider(new ThrowingRoleDeletedHandler());
    EventBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    Assert.Equal("handler failed", exception.Message);
    Assert.IsNotType<TargetInvocationException>(exception);
  }

  [Fact(DisplayName = "PublishAsync: it should stop remaining handlers when a handler throws.")]
  public async Task Given_FirstHandlerFailure_When_PublishAsync_Then_RemainingSkipped()
  {
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> first = new();
    Mock<IEventHandler<RoleDeleted>> second = new();
    first.Setup(x => x.HandleAsync(@event, _cancellationToken)).ThrowsAsync(new InvalidOperationException("handler failed"));
    using ServiceProvider provider = BuildProvider(first.Object, second.Object);
    EventBus bus = new(provider);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.PublishAsync(@event, eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    second.Verify(x => x.HandleAsync(It.IsAny<RoleDeleted>(), It.IsAny<CancellationToken>()), Times.Never);
  }

  [Fact(DisplayName = "PublishAsync: it should throw InvalidOperationException when HandleAsync is not a public method.")]
  public async Task Given_ExplicitHandler_When_PublishAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(new ExplicitRoleDeletedHandler());
    EventBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "PublishAsync: it should throw InvalidOperationException when the handler method is missing.")]
  public async Task Given_MissingHandleMethod_When_PublishAsync_Then_InvalidOperationException()
  {
    TestableEventBus bus = new(new ServiceCollection().BuildServiceProvider(), [new object()]);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "PublishAsync: it should throw InvalidOperationException when HandleAsync does not return a Task.")]
  public async Task Given_NonTaskHandler_When_PublishAsync_Then_InvalidOperationException()
  {
    TestableEventBus bus = new(new ServiceCollection().BuildServiceProvider(), [new NonTaskRoleDeletedHandler()]);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.PublishAsync(new RoleDeleted(), eventId: null, id: null, linkedContext: null, cancellationToken: _cancellationToken));

    Assert.Contains(nameof(Task), exception.Message);
  }

  private static ServiceProvider BuildProvider(params IEventHandler<RoleDeleted>[] handlers)
    => BuildProvider(handlers, roleCreatedHandler: null);

  private static ServiceProvider BuildProvider(IEventHandler<RoleDeleted>[] handlers, IEventHandler<RoleCreated>? roleCreatedHandler)
  {
    ServiceCollection services = new();
    foreach (IEventHandler<RoleDeleted> handler in handlers)
    {
      services.AddSingleton(handler);
    }
    if (roleCreatedHandler is not null)
    {
      services.AddSingleton(roleCreatedHandler);
    }
    return services.BuildServiceProvider();
  }

  private static ServiceProvider BuildProvider(IEventHandler<RoleDeleted> handler)
    => BuildProvider([handler]);

  private static ServiceProvider BuildProvider(IEventHandler<RoleCreated> roleCreatedHandler)
    => BuildProvider([], roleCreatedHandler);

  private sealed class ExplicitRoleDeletedHandler : IEventHandler<RoleDeleted>
  {
    Task IEventHandler<RoleDeleted>.HandleAsync(RoleDeleted @event, CancellationToken cancellationToken) => Task.CompletedTask;
  }

  private sealed class ThrowingRoleDeletedHandler : IEventHandler<RoleDeleted>
  {
    public Task HandleAsync(RoleDeleted @event, CancellationToken cancellationToken)
      => throw new InvalidOperationException("handler failed");
  }

  private sealed class NonTaskRoleDeletedHandler
  {
    public void HandleAsync(RoleDeleted @event, CancellationToken cancellationToken)
    {
    }
  }

  private sealed class TestableEventBus : EventBus
  {
    private readonly IReadOnlyCollection<object> _handlers;

    public TestableEventBus(IServiceProvider serviceProvider, IReadOnlyCollection<object> handlers) : base(serviceProvider)
    {
      _handlers = handlers;
    }

    protected override Task<IReadOnlyCollection<object>> GetHandlersAsync(DomainEvent @event, CancellationToken cancellationToken)
    {
      return Task.FromResult(_handlers);
    }
  }
}
