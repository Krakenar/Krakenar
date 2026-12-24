using Bogus;
using Krakenar.Core;
using Krakenar.Core.Roles.Events;
using Krakenar.Infrastructure.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

[Trait(Traits.Category, Categories.Unit)]
public class OutboxEntityTests
{
  private readonly Faker _faker = new();
  private readonly EventSerializer _serializer = new();

  [Fact(DisplayName = "ctor: it should schedule the first attempt from the event occurrence time.")]
  public void Given_Event_When_Constructed_Then_NextAttemptOnSet()
  {
    DateTime occurredOn = new(2026, 6, 15, 12, 0, 0, DateTimeKind.Utc);
    EventEntity @event = CreateEvent(occurredOn);

    OutboxEntity outbox = new(@event);

    Assert.Same(@event, outbox.Event);
    Assert.Equal(@event.EventId, outbox.EventId);
    Assert.Equal(occurredOn, outbox.NextAttemptOn);
    Assert.Equal(DateTimeKind.Utc, outbox.NextAttemptOn?.Kind);
    Assert.Null(outbox.PublishedOn);
    Assert.Equal(0, outbox.Attempts);
    Assert.Null(outbox.ExpiresOn);
    Assert.Null(outbox.Error);
  }

  [Fact(DisplayName = "ctor: it should store the optional expiration as UTC.")]
  public void Given_ExpiresOn_When_Constructed_Then_ExpiresOnSet()
  {
    EventEntity @event = CreateEvent();
    DateTime expiresOn = new(2026, 7, 1, 8, 30, 0, DateTimeKind.Utc);

    OutboxEntity outbox = new(@event, expiresOn);

    Assert.Equal(expiresOn, outbox.ExpiresOn);
    Assert.Equal(DateTimeKind.Utc, outbox.ExpiresOn?.Kind);
  }

  [Theory(DisplayName = "ctor: it should convert the event occurrence time to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_OccurredOnKind_When_Constructed_Then_NextAttemptOnUtc(DateTimeKind kind)
  {
    DateTime occurredOn = DateTime.SpecifyKind(new DateTime(2026, 6, 15, 12, 0, 0), kind);
    EventEntity @event = CreateEvent();
    SetOccurredOn(@event, occurredOn);

    OutboxEntity outbox = new(@event);

    Assert.Equal(occurredOn.AsUniversalTime(), outbox.NextAttemptOn);
    Assert.Equal(DateTimeKind.Utc, outbox.NextAttemptOn?.Kind);
  }

  [Theory(DisplayName = "ctor: it should convert the optional expiration to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_ExpiresOnKind_When_Constructed_Then_ExpiresOnUtc(DateTimeKind kind)
  {
    EventEntity @event = CreateEvent();
    DateTime expiresOn = DateTime.SpecifyKind(new DateTime(2026, 7, 1, 8, 30, 0), kind);

    OutboxEntity outbox = new(@event, expiresOn);

    Assert.Equal(expiresOn.AsUniversalTime(), outbox.ExpiresOn);
    Assert.Equal(DateTimeKind.Utc, outbox.ExpiresOn?.Kind);
  }

  [Fact(DisplayName = "ctor: it should throw NullReferenceException when the event is null.")]
  public void Given_NullEvent_When_Constructed_Then_NullReferenceException()
  {
    Assert.Throws<NullReferenceException>(() => new OutboxEntity(null!));
  }

  [Fact(DisplayName = "Fail: it should increment attempts and record the next attempt and error.")]
  public void Given_Failure_When_Fail_Then_RetryScheduled()
  {
    OutboxEntity outbox = new(CreateEvent());
    DateTime nextAttemptOn = new(2026, 6, 15, 12, 5, 0, DateTimeKind.Utc);
    string error = _faker.Lorem.Sentence();

    outbox.Fail(nextAttemptOn, error);

    Assert.Equal(1, outbox.Attempts);
    Assert.Equal(nextAttemptOn, outbox.NextAttemptOn);
    Assert.Equal(error, outbox.Error);
    Assert.Null(outbox.PublishedOn);
  }

  [Fact(DisplayName = "Fail: it should clear the next attempt when retries are exhausted.")]
  public void Given_NoNextAttempt_When_Fail_Then_NextAttemptOnCleared()
  {
    OutboxEntity outbox = new(CreateEvent());
    string error = _faker.Lorem.Sentence();

    outbox.Fail(nextAttemptOn: null, error);

    Assert.Equal(1, outbox.Attempts);
    Assert.Null(outbox.NextAttemptOn);
    Assert.Equal(error, outbox.Error);
  }

  [Theory(DisplayName = "Fail: it should convert the next attempt time to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_NextAttemptOnKind_When_Fail_Then_NextAttemptOnUtc(DateTimeKind kind)
  {
    OutboxEntity outbox = new(CreateEvent());
    DateTime nextAttemptOn = DateTime.SpecifyKind(new DateTime(2026, 6, 15, 12, 5, 0), kind);

    outbox.Fail(nextAttemptOn, _faker.Lorem.Word());

    Assert.Equal(nextAttemptOn.AsUniversalTime(), outbox.NextAttemptOn);
    Assert.Equal(DateTimeKind.Utc, outbox.NextAttemptOn?.Kind);
  }

  [Fact(DisplayName = "Fail: it should keep a null error when none is provided.")]
  public void Given_NullError_When_Fail_Then_ErrorNull()
  {
    OutboxEntity outbox = new(CreateEvent());

    outbox.Fail(DateTime.UtcNow, error: null);

    Assert.Null(outbox.Error);
    Assert.Equal(1, outbox.Attempts);
  }

  [Fact(DisplayName = "Succeed: it should mark the event published and clear retry state.")]
  public void Given_Timestamp_When_Succeed_Then_Published()
  {
    OutboxEntity outbox = new(CreateEvent());
    outbox.Fail(DateTime.UtcNow.AddMinutes(1), _faker.Lorem.Sentence());
    DateTime publishedOn = new(2026, 6, 15, 12, 10, 0, DateTimeKind.Utc);

    outbox.Succeed(publishedOn);

    Assert.Equal(publishedOn, outbox.PublishedOn);
    Assert.Equal(DateTimeKind.Utc, outbox.PublishedOn?.Kind);
    Assert.Equal(2, outbox.Attempts);
    Assert.Null(outbox.NextAttemptOn);
    Assert.Null(outbox.Error);
  }

  [Fact(DisplayName = "Succeed: it should use the current local time when no timestamp is provided.")]
  public void Given_NoTimestamp_When_Succeed_Then_PublishedOnNowUtc()
  {
    OutboxEntity outbox = new(CreateEvent());
    DateTime before = DateTime.Now.AsUniversalTime();

    outbox.Succeed();

    DateTime after = DateTime.Now.AsUniversalTime();
    DateTime publishedOn = Assert.NotNull(outbox.PublishedOn);
    Assert.Equal(DateTimeKind.Utc, publishedOn.Kind);
    Assert.InRange(publishedOn, before, after);
    Assert.Equal(1, outbox.Attempts);
    Assert.Null(outbox.NextAttemptOn);
    Assert.Null(outbox.Error);
  }

  [Theory(DisplayName = "Succeed: it should convert the publication timestamp to UTC.")]
  [InlineData(DateTimeKind.Utc)]
  [InlineData(DateTimeKind.Local)]
  [InlineData(DateTimeKind.Unspecified)]
  public void Given_TimestampKind_When_Succeed_Then_PublishedOnUtc(DateTimeKind kind)
  {
    OutboxEntity outbox = new(CreateEvent());
    DateTime timestamp = DateTime.SpecifyKind(new DateTime(2026, 6, 15, 12, 10, 0), kind);

    outbox.Succeed(timestamp);

    Assert.Equal(timestamp.AsUniversalTime(), outbox.PublishedOn);
    Assert.Equal(DateTimeKind.Utc, outbox.PublishedOn?.Kind);
  }

  [Fact(DisplayName = "Equals: it should compare outbox rows by event identifier.")]
  public void Given_SameEventId_When_Equals_Then_True()
  {
    OutboxEntity left = new(CreateEvent());
    OutboxEntity right = new(CreateEvent());
    SetEventId(left, 42);
    SetEventId(right, 42);

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Equal(42.GetHashCode(), left.GetHashCode());
  }

  [Fact(DisplayName = "Equals: it should distinguish outbox rows with different event identifiers.")]
  public void Given_DifferentEventId_When_Equals_Then_False()
  {
    OutboxEntity left = new(CreateEvent());
    OutboxEntity right = new(CreateEvent());
    SetEventId(left, 1);
    SetEventId(right, 2);

    Assert.False(left.Equals(right));
  }

  [Fact(DisplayName = "Equals: it should return false for null and other types.")]
  public void Given_OtherObject_When_Equals_Then_False()
  {
    OutboxEntity outbox = new(CreateEvent());

    Assert.False(outbox.Equals(null));
    Assert.False(outbox.Equals("outbox"));
  }

  [Fact(DisplayName = "ToString: it should include the event identifier.")]
  public void Given_Outbox_When_ToString_Then_EventIdIncluded()
  {
    OutboxEntity outbox = new(CreateEvent());
    SetEventId(outbox, 7);

    Assert.Contains("EventId=7", outbox.ToString());
  }

  private EventEntity CreateEvent(DateTime? occurredOn = null)
  {
    RoleDeleted @event = new()
    {
      OccurredOn = occurredOn ?? DateTime.UtcNow,
      Version = 1
    };
    return new EventEntity(StreamId.NewId(), @event, _serializer);
  }

  private static void SetOccurredOn(EventEntity @event, DateTime occurredOn)
  {
    typeof(EventEntity).GetProperty(nameof(EventEntity.OccurredOn))!.SetValue(@event, occurredOn);
  }

  private static void SetEventId(OutboxEntity outbox, long eventId)
  {
    typeof(OutboxEntity).GetProperty(nameof(OutboxEntity.EventId))!.SetValue(outbox, eventId);
  }
}
