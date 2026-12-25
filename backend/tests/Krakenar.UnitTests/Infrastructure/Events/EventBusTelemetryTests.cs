using Krakenar.Core;
using Krakenar.Core.Roles.Events;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class EventBusTelemetryTests
{
  private readonly CancellationToken _cancellationToken = default;

  [Fact(DisplayName = "PublishAsync: it should emit a domain event span with the event name.")]
  public async Task Given_Handler_When_PublishAsync_Then_DomainEventSpanEmitted()
  {
    using ActivityCollector collector = new();
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, _cancellationToken)).Returns(Task.CompletedTask);
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(@event, linkedContext: null, _cancellationToken);

    Activity activity = collector.Single(nameof(RoleDeleted));
    Assert.Equal(nameof(RoleDeleted), activity.GetTagItem("krakenar.domain_event.name"));
    Assert.Null(activity.GetTagItem("krakenar.domain_event.id"));
    Assert.Null(activity.GetTagItem("krakenar.domain_event.event_id"));
    Assert.Equal(ActivityStatusCode.Unset, activity.Status);
  }

  [Fact(DisplayName = "PublishAsync: it should tag the domain event span with the persisted identifiers.")]
  public async Task Given_PersistedIdentifiers_When_PublishAsync_Then_DomainEventSpanTagged()
  {
    using ActivityCollector collector = new();
    RoleDeleted @event = new();
    Guid id = Guid.NewGuid();
    const long eventId = 42;
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, _cancellationToken)).Returns(Task.CompletedTask);
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    await bus.PublishAsync(@event, linkedContext: null, _cancellationToken, id, eventId);

    Activity activity = collector.Single(nameof(RoleDeleted));
    Assert.Equal(nameof(RoleDeleted), activity.GetTagItem("krakenar.domain_event.name"));
    Assert.Equal(id, activity.GetTagItem("krakenar.domain_event.id"));
    Assert.Equal(eventId, activity.GetTagItem("krakenar.domain_event.event_id"));
  }

  [Fact(DisplayName = "PublishAsync: it should mark the domain event span as failed when a handler throws.")]
  public async Task Given_HandlerFailure_When_PublishAsync_Then_DomainEventSpanFailed()
  {
    using ActivityCollector collector = new();
    RoleDeleted @event = new();
    Mock<IEventHandler<RoleDeleted>> handler = new();
    handler.Setup(x => x.HandleAsync(@event, _cancellationToken)).ThrowsAsync(new InvalidOperationException("handler failed"));
    using ServiceProvider provider = BuildProvider(handler.Object);
    EventBus bus = new(provider);

    await Assert.ThrowsAsync<InvalidOperationException>(() => bus.PublishAsync(@event, linkedContext: null, _cancellationToken));

    Activity activity = collector.Single(nameof(RoleDeleted));
    Assert.Equal(ActivityStatusCode.Error, activity.Status);
    Assert.Equal("handler failed", activity.StatusDescription);
  }

  private static ServiceProvider BuildProvider(params IEventHandler<RoleDeleted>[] handlers)
  {
    ServiceCollection services = new();
    foreach (IEventHandler<RoleDeleted> handler in handlers)
    {
      services.AddSingleton(handler);
    }
    return services.BuildServiceProvider();
  }
}
