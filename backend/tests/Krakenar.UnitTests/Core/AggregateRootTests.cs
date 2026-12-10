using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class AggregateRootTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Raise: it should record the first change, dispatch it, and initialize the audit fields.")]
  public void Given_FirstChange_When_Raise_Then_Initialized()
  {
    StreamId streamId = StreamId.NewId();
    TestAggregate aggregate = new(streamId);
    Assert.False(aggregate.HasChanges);
    Assert.Empty(aggregate.Changes);
    Assert.Equal(0, aggregate.Version);
    Assert.False(aggregate.IsDeleted);

    ActorId principal = new(UserId.NewId(null));
    UserId subject = UserId.NewId(RealmId.NewId());
    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(principal)
      .WithSubject(subject)
      .Build();
    DateTime occurredOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc);
    string name = _faker.Lorem.Word();
    TestEvent created = new(name);

    aggregate.Record(created, occurredOn, party);

    Assert.True(aggregate.HasChanges);
    Assert.Equal([created], aggregate.Changes);
    Assert.Equal(1, created.Version);
    Assert.Equal(occurredOn, created.OccurredOn);
    Assert.Equal(principal, created.Principal);
    Assert.Equal(subject, created.Subject);
    Assert.Equal(1, aggregate.Version);
    Assert.Equal(new ActorId(subject), aggregate.CreatedBy);
    Assert.Equal(new ActorId(subject), aggregate.UpdatedBy);
    Assert.Equal(occurredOn, aggregate.CreatedOn);
    Assert.Equal(occurredOn, aggregate.UpdatedOn);
    Assert.Equal(name, aggregate.LastName);
  }

  [Fact(DisplayName = "Raise: it should keep the creation audit and advance the version on later changes.")]
  public void Given_LaterChange_When_Raise_Then_CreationPreserved()
  {
    TestAggregate aggregate = new(StreamId.NewId());
    ActorId creatorPrincipal = new(UserId.NewId(null));
    ActingParty creator = new ActingPartyBuilder().WithPrincipal(creatorPrincipal).Build();
    DateTime createdOn = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    aggregate.Record(new TestEvent(_faker.Lorem.Word()), createdOn, creator);

    ActorId editorPrincipal = new(UserId.NewId(null));
    ActingParty editor = new ActingPartyBuilder().WithPrincipal(editorPrincipal).Build();
    DateTime updatedOn = new(2025, 6, 7, 8, 9, 10, DateTimeKind.Utc);
    TestEvent updated = new(_faker.Lorem.Word());
    aggregate.Record(updated, updatedOn, editor);

    Assert.Equal(2, aggregate.Version);
    Assert.Equal(2, updated.Version);
    Assert.Equal(creatorPrincipal, aggregate.CreatedBy);
    Assert.Equal(createdOn, aggregate.CreatedOn);
    Assert.Equal(editorPrincipal, aggregate.UpdatedBy);
    Assert.Equal(updatedOn, aggregate.UpdatedOn);
    Assert.Equal(2, aggregate.Changes.Count);
  }

  [Fact(DisplayName = "Raise: it should leave the actor empty when no party is supplied.")]
  public void Given_NoParty_When_Raise_Then_ActorEmpty()
  {
    TestAggregate aggregate = new(StreamId.NewId());
    TestEvent created = new(_faker.Lorem.Word());

    aggregate.Record(created);

    Assert.Null(created.Principal);
    Assert.Null(created.Subject);
    Assert.Null(aggregate.CreatedBy);
    Assert.Null(aggregate.UpdatedBy);
    Assert.Equal(created.OccurredOn, aggregate.CreatedOn);
  }

  [Fact(DisplayName = "Raise: it should prefer the subject over the principal.")]
  public void Given_Subject_When_Raise_Then_SubjectRecorded()
  {
    ActorId principal = new(UserId.NewId(null));
    UserId subject = UserId.NewId(RealmId.NewId());
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).WithSubject(subject).Build();
    TestAggregate aggregate = new(StreamId.NewId());

    aggregate.Record(new TestEvent(_faker.Lorem.Word()), party: party);

    Assert.Equal(principal, aggregate.Changes.Single().Principal);
    Assert.Equal(new ActorId(subject), aggregate.CreatedBy);
    Assert.NotEqual(aggregate.Changes.Single().Principal, aggregate.CreatedBy);
  }

  [Fact(DisplayName = "Raise: it should mark the aggregate as deleted when an IDeleteEvent is raised.")]
  public void Given_DeleteEvent_When_Raise_Then_IsDeletedTrue()
  {
    TestAggregate aggregate = new(StreamId.NewId());
    aggregate.Record(new TestEvent(_faker.Lorem.Word()));

    aggregate.Record(new TestDeletedEvent());

    Assert.True(aggregate.IsDeleted);
    Assert.Equal(2, aggregate.Version);
  }

  [Fact(DisplayName = "ClearChanges: it should drop recorded changes without rewinding the version.")]
  public void Given_Changes_When_ClearChanges_Then_VersionKept()
  {
    TestAggregate aggregate = new(StreamId.NewId());
    aggregate.Record(new TestEvent(_faker.Lorem.Word()));
    aggregate.Record(new TestEvent(_faker.Lorem.Word()));
    Assert.Equal(2, aggregate.Version);

    aggregate.ClearChanges();

    Assert.False(aggregate.HasChanges);
    Assert.Empty(aggregate.Changes);
    Assert.Equal(2, aggregate.Version);

    aggregate.Record(new TestEvent(_faker.Lorem.Word()));
    Assert.Equal(3, aggregate.Version);
    Assert.Single(aggregate.Changes);
  }

  [Fact(DisplayName = "Raise: it should keep earlier event versions and clear the actor when a later change has no party.")]
  public void Given_LaterChangeWithoutParty_When_Raise_Then_ActorCleared()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorId(UserId.NewId(null))).Build();
    TestAggregate aggregate = new(StreamId.NewId());
    TestEvent created = new(_faker.Lorem.Word());
    aggregate.Record(created, party: party);
    ActorId createdBy = aggregate.CreatedBy!;

    TestEvent updated = new(_faker.Lorem.Word());
    aggregate.Record(updated);

    Assert.Equal(1, created.Version);
    Assert.Equal(2, updated.Version);
    Assert.Equal(createdBy, aggregate.CreatedBy);
    Assert.Null(updated.Principal);
    Assert.Null(updated.Subject);
    Assert.Null(aggregate.UpdatedBy);
  }

  [Fact(DisplayName = "ClearChanges: it should keep the creation audit.")]
  public void Given_CreatedAggregate_When_ClearChanges_Then_AuditKept()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorId(UserId.NewId(null))).Build();
    TestAggregate aggregate = new(StreamId.NewId());
    aggregate.Record(new TestEvent(_faker.Lorem.Word()), party: party);
    ActorId? createdBy = aggregate.CreatedBy;
    DateTime createdOn = aggregate.CreatedOn;

    aggregate.ClearChanges();

    Assert.Equal(createdBy, aggregate.CreatedBy);
    Assert.Equal(createdOn, aggregate.CreatedOn);
    Assert.Equal(1, aggregate.Version);
    Assert.Empty(aggregate.Changes);
  }

  [Fact(DisplayName = "Equals: it should compare the stream identifier.")]
  public void Given_Aggregates_When_Equals_Then_IdCompared()
  {
    StreamId streamId = StreamId.NewId();
    TestAggregate left = new(streamId);
    TestAggregate right = new(streamId);
    TestAggregate other = new(StreamId.NewId());

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(streamId));
  }

  [Fact(DisplayName = "ToString: it should include the stream identifier.")]
  public void Given_Aggregate_When_ToString_Then_Id()
  {
    StreamId streamId = StreamId.NewId();
    TestAggregate aggregate = new(streamId);

    Assert.EndsWith($"(Id={streamId})", aggregate.ToString());
  }

  [Fact(DisplayName = "Changes: it should not allow callers to add changes directly.")]
  public void Given_Changes_When_Add_Then_NotSupportedException()
  {
    TestAggregate aggregate = new(StreamId.NewId());
    ICollection<DomainEvent> changes = Assert.IsAssignableFrom<ICollection<DomainEvent>>(aggregate.Changes);

    Assert.Throws<NotSupportedException>(() => changes.Add(new TestEvent(_faker.Lorem.Word())));
  }

  private sealed class TestAggregate : AggregateRoot
  {
    public TestAggregate(StreamId id) : base(id)
    {
    }

    public string? LastName { get; private set; }

    public void Record(DomainEvent @event, DateTime? occurredOn = null, ActingParty? party = null)
    {
      Raise(@event, occurredOn, party);
    }

    private void Handle(TestEvent @event)
    {
      LastName = @event.Name;
    }
  }

  private sealed record TestEvent(string Name) : DomainEvent;

  private sealed record TestDeletedEvent : DomainEvent, IDeleteEvent;
}
