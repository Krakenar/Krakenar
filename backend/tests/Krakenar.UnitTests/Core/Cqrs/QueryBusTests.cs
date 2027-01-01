using Krakenar.Core.Cqrs;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
public class QueryBusTests
{
  private readonly CancellationToken _cancellationToken;

  public QueryBusTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should return the handler result.")]
  public async Task Given_Handler_When_ExecuteAsync_Then_ResultReturned()
  {
    PingQuery query = new("pong");
    using ServiceProvider provider = BuildProvider(new PingQueryHandler());
    QueryBus bus = new(provider);

    string result = await bus.ExecuteAsync(query, _cancellationToken);

    Assert.Equal("pong", result);
  }

  [Fact(DisplayName = "ExecuteAsync: it should forward the cancellation token to the handler.")]
  public async Task Given_CancellationToken_When_ExecuteAsync_Then_TokenForwarded()
  {
    using CancellationTokenSource cts = new();
    PingQuery query = new("pong");
    Mock<IQueryHandler<PingQuery, string>> handler = new();
    handler.Setup(x => x.HandleAsync(query, cts.Token)).ReturnsAsync("pong");
    using ServiceProvider provider = BuildProvider(handler.Object);
    QueryBus bus = new(provider);

    string result = await bus.ExecuteAsync(query, cts.Token);

    Assert.Equal("pong", result);
    handler.Verify(x => x.HandleAsync(query, cts.Token), Times.Once);
  }

  [Fact(DisplayName = "ExecuteAsync: it should propagate an exception thrown by an asynchronous handler.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_ExceptionPropagated()
  {
    PingQuery query = new("pong");
    InvalidOperationException expected = new("handler failed");
    Mock<IQueryHandler<PingQuery, string>> handler = new();
    handler.Setup(x => x.HandleAsync(query, _cancellationToken)).ThrowsAsync(expected);
    using ServiceProvider provider = BuildProvider(handler.Object);
    QueryBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(query, _cancellationToken));

    Assert.Same(expected, exception);
  }

  [Fact(DisplayName = "ExecuteAsync: it should propagate a synchronous exception thrown by a handler.")]
  public async Task Given_SynchronousHandlerFailure_When_ExecuteAsync_Then_ExceptionPropagated()
  {
    using ServiceProvider provider = BuildProvider(new ThrowingPingQueryHandler());
    QueryBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Assert.Equal("handler failed", exception.Message);
    Assert.IsNotType<TargetInvocationException>(exception);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when no handler is registered.")]
  public async Task Given_NoHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = new ServiceCollection().BuildServiceProvider();
    QueryBus bus = new(provider);
    PingQuery query = new("pong");

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(query, _cancellationToken));

    Assert.Equal($"Exactly one handler was expected for query of type '{typeof(PingQuery)}', but none was found.", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when many handlers are registered.")]
  public async Task Given_ManyHandlers_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(new PingQueryHandler(), new PingQueryHandler());
    QueryBus bus = new(provider);
    PingQuery query = new("pong");

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(query, _cancellationToken));

    Assert.Equal($"Exactly one handler was expected for query of type '{typeof(PingQuery)}', but 2 were found.", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should ignore handlers registered for another query type.")]
  public async Task Given_OtherQueryHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(otherHandler: new OtherQueryHandler());
    QueryBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Assert.Contains("none was found", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when HandleAsync is not a public method.")]
  public async Task Given_ExplicitHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    using ServiceProvider provider = BuildProvider(new ExplicitPingQueryHandler());
    QueryBus bus = new(provider);

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when the handler method is missing.")]
  public async Task Given_MissingHandleMethod_When_ExecuteAsync_Then_InvalidOperationException()
  {
    TestableQueryBus bus = new(new ServiceCollection().BuildServiceProvider(), new object());

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Assert.Contains("HandleAsync", exception.Message);
  }

  [Fact(DisplayName = "ExecuteAsync: it should throw InvalidOperationException when HandleAsync does not return a Task.")]
  public async Task Given_NonTaskHandler_When_ExecuteAsync_Then_InvalidOperationException()
  {
    TestableQueryBus bus = new(new ServiceCollection().BuildServiceProvider(), new NonTaskPingQueryHandler());

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Assert.Contains(nameof(Task), exception.Message);
  }

  private static ServiceProvider BuildProvider(params IQueryHandler<PingQuery, string>[] handlers)
    => BuildProvider(handlers, otherHandler: null);

  private static ServiceProvider BuildProvider(IQueryHandler<PingQuery, string>[] handlers, IQueryHandler<OtherQuery, string>? otherHandler)
  {
    ServiceCollection services = new();
    foreach (IQueryHandler<PingQuery, string> handler in handlers)
    {
      services.AddSingleton(handler);
    }
    if (otherHandler is not null)
    {
      services.AddSingleton(otherHandler);
    }
    return services.BuildServiceProvider();
  }

  private static ServiceProvider BuildProvider(IQueryHandler<PingQuery, string> handler)
    => BuildProvider([handler]);

  private static ServiceProvider BuildProvider(IQueryHandler<OtherQuery, string> otherHandler)
    => BuildProvider([], otherHandler);

  public sealed record PingQuery(string Value) : IQuery<string>;
  public sealed record OtherQuery : IQuery<string>;

  public sealed class PingQueryHandler : IQueryHandler<PingQuery, string>
  {
    public Task<string> HandleAsync(PingQuery query, CancellationToken cancellationToken) => Task.FromResult(query.Value);
  }

  public sealed class OtherQueryHandler : IQueryHandler<OtherQuery, string>
  {
    public Task<string> HandleAsync(OtherQuery query, CancellationToken cancellationToken) => Task.FromResult("other");
  }

  public sealed class ThrowingPingQueryHandler : IQueryHandler<PingQuery, string>
  {
    public Task<string> HandleAsync(PingQuery query, CancellationToken cancellationToken)
      => throw new InvalidOperationException("handler failed");
  }

  public sealed class ExplicitPingQueryHandler : IQueryHandler<PingQuery, string>
  {
    Task<string> IQueryHandler<PingQuery, string>.HandleAsync(PingQuery query, CancellationToken cancellationToken)
      => Task.FromResult(query.Value);
  }

  private sealed class NonTaskPingQueryHandler
  {
    public static string HandleAsync(PingQuery query, CancellationToken cancellationToken) => query.Value;
  }

  private sealed class TestableQueryBus : QueryBus
  {
    private readonly object _handler;

    public TestableQueryBus(IServiceProvider serviceProvider, object handler) : base(serviceProvider)
    {
      _handler = handler;
    }

    protected override Task<object> GetHandlerAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken)
    {
      return Task.FromResult(_handler);
    }
  }
}
