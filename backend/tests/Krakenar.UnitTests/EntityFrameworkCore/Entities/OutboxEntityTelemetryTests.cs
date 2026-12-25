using Krakenar.Core;
using Krakenar.Core.Roles.Events;
using Krakenar.Infrastructure.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

[Trait(Traits.Category, Categories.Unit)]
[Collection(nameof(KrakenarActivityCollection))]
public class OutboxEntityTelemetryTests
{
  private readonly EventSerializer _serializer = new();

  [Fact(DisplayName = "ctor: it should store the current W3C trace parent and trace state.")]
  public void Given_CurrentW3CActivity_When_Constructed_Then_TraceContextStored()
  {
    using ActivityCollector collector = new();
    EventEntity @event = CreateEvent();

    using (Activity? activity = KrakenarActivity.Start("CreateOrReplaceRoleCommand"))
    {
      Assert.NotNull(activity);
      activity.TraceStateString = "krakenar=outbox";

      OutboxEntity outbox = new(@event);

      Assert.Equal(activity.Id, outbox.TraceParent);
      Assert.Equal("krakenar=outbox", outbox.TraceState);
    }
  }

  [Fact(DisplayName = "ctor: it should leave the trace context empty when no activity is current.")]
  public void Given_NoCurrentActivity_When_Constructed_Then_TraceContextEmpty()
  {
    Activity.Current = null;
    EventEntity @event = CreateEvent();

    OutboxEntity outbox = new(@event);

    Assert.Null(outbox.TraceParent);
    Assert.Null(outbox.TraceState);
  }

  [Fact(DisplayName = "ctor: it should ignore a current activity that is not W3C.")]
  public void Given_HierarchicalActivity_When_Constructed_Then_TraceContextEmpty()
  {
    EventEntity @event = CreateEvent();
    using Activity activity = new("legacy");
    activity.SetIdFormat(ActivityIdFormat.Hierarchical);
    activity.Start();

    OutboxEntity outbox = new(@event);

    Assert.Null(outbox.TraceParent);
    Assert.Null(outbox.TraceState);
  }

  private EventEntity CreateEvent()
  {
    RoleDeleted @event = new()
    {
      OccurredOn = DateTime.UtcNow,
      Version = 1
    };
    return new EventEntity(StreamId.NewId(), @event, _serializer);
  }
}
