using Microsoft.Extensions.DependencyInjection;

namespace Krakenar.Core.Cqrs;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class QueryBusTelemetryTests
{
  private readonly CancellationToken _cancellationToken;

  public QueryBusTelemetryTests()
  {
    _cancellationToken = default;
  }

  [Fact(DisplayName = "ExecuteAsync: it should emit a query span with CQRS tags.")]
  public async Task Given_Handler_When_ExecuteAsync_Then_QuerySpanEmitted()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = BuildProvider(new PingQueryHandler());
    QueryBus bus = new(provider);

    await bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken);

    Activity activity = collector.Single(nameof(PingQuery));
    Assert.Equal("query", activity.GetTagItem("krakenar.cqrs.type"));
    Assert.Equal(nameof(PingQuery), activity.GetTagItem("krakenar.cqrs.name"));
    Assert.Equal(ActivityStatusCode.Unset, activity.Status);
  }

  [Fact(DisplayName = "ExecuteAsync: it should mark the query span as failed when the handler throws.")]
  public async Task Given_HandlerFailure_When_ExecuteAsync_Then_QuerySpanFailed()
  {
    using ActivityCollector collector = new();
    using ServiceProvider provider = BuildProvider(new ThrowingPingQueryHandler());
    QueryBus bus = new(provider);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.ExecuteAsync(new PingQuery("pong"), _cancellationToken));

    Activity activity = collector.Single(nameof(PingQuery));
    Assert.Equal(ActivityStatusCode.Error, activity.Status);
    Assert.Equal("handler failed", activity.StatusDescription);
  }

  private static ServiceProvider BuildProvider(IQueryHandler<PingQuery, string> handler)
  {
    ServiceCollection services = new();
    services.AddSingleton(handler);
    return services.BuildServiceProvider();
  }

  public sealed record PingQuery(string Value) : IQuery<string>;

  public sealed class PingQueryHandler : IQueryHandler<PingQuery, string>
  {
    public Task<string> HandleAsync(PingQuery query, CancellationToken cancellationToken) => Task.FromResult(query.Value);
  }

  public sealed class ThrowingPingQueryHandler : IQueryHandler<PingQuery, string>
  {
    public Task<string> HandleAsync(PingQuery query, CancellationToken cancellationToken)
      => throw new InvalidOperationException("handler failed");
  }
}
