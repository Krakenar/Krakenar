using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Actors;
using Logitar;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class AggregateRootTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "Apply: it should record the first change and initialize the audit fields.")]
  public void Given_FirstChange_When_Apply_Then_Initialized()
  {
    string streamId = _faker.Random.AlphaNumeric(16);
    TestAggregate aggregate = new(streamId);
    Assert.False(aggregate.HasChanges);
    Assert.Empty(aggregate.Changes);
    Assert.Equal(0, aggregate.Version);

    ActingParty party = new ActingPartyBuilder()
      .WithPrincipal(new ActorDtoBuilder().AsApiKey().WithDisplayName(_faker.Person.FullName).Build())
      .WithSubject(new UserDtoBuilder().WithUniqueName(_faker.Internet.UserName()).Build())
      .Build();
    DateTime occurredOn = new(2026, 3, 4, 5, 6, 7, DateTimeKind.Unspecified);
    TestEvent created = new(_faker.Lorem.Word());

    aggregate.Raise(created, occurredOn, party);

    Assert.True(aggregate.HasChanges);
    Assert.Equal([created], aggregate.Changes);
    Assert.Equal(streamId, created.EntityId);
    Assert.Equal(1, created.Version);
    Assert.Equal(occurredOn, created.OccurredOn);
    Assert.Equal(party.Principal.GetActorId(), created.Principal);
    string subjectId = party.Subject!.GetActorId();
    Assert.Equal(subjectId, created.Subject);
    Assert.Equal(1, aggregate.Version);
    Assert.Equal(subjectId, aggregate.CreatedBy);
    Assert.Equal(subjectId, aggregate.UpdatedBy);
    Assert.Equal(occurredOn.AsUniversalTime(), aggregate.CreatedOn);
    Assert.Equal(occurredOn.AsUniversalTime(), aggregate.UpdatedOn);
    Assert.Equal(DateTimeKind.Utc, aggregate.CreatedOn.Kind);
  }

  [Fact(DisplayName = "Apply: it should keep the creation audit and advance the version on later changes.")]
  public void Given_LaterChange_When_Apply_Then_CreationPreserved()
  {
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(12));
    ActingParty creator = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    DateTime createdOn = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);
    aggregate.Raise(new TestEvent(_faker.Lorem.Word()), createdOn, creator);

    ActingParty editor = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsApiKey().Build()).Build();
    DateTime updatedOn = new(2025, 6, 7, 8, 9, 10, DateTimeKind.Utc);
    TestEvent updated = new(_faker.Lorem.Word());
    aggregate.Raise(updated, updatedOn, editor);

    Assert.Equal(2, aggregate.Version);
    Assert.Equal(2, updated.Version);
    Assert.Equal(creator.Principal.GetActorId(), aggregate.CreatedBy);
    Assert.Equal(createdOn.AsUniversalTime(), aggregate.CreatedOn);
    Assert.Equal(editor.Principal.GetActorId(), aggregate.UpdatedBy);
    Assert.Equal(updatedOn.AsUniversalTime(), aggregate.UpdatedOn);
    Assert.Equal(2, aggregate.Changes.Count);
  }

  [Fact(DisplayName = "Apply: it should leave the actor empty when no party is supplied.")]
  public void Given_NoParty_When_Apply_Then_ActorEmpty()
  {
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(12));
    TestEvent created = new(_faker.Lorem.Word());

    aggregate.Raise(created);

    Assert.Null(created.Principal);
    Assert.Null(created.Subject);
    Assert.Null(aggregate.CreatedBy);
    Assert.Null(aggregate.UpdatedBy);
    Assert.Equal(created.OccurredOn.AsUniversalTime(), aggregate.CreatedOn);
  }

  [Fact(DisplayName = "Apply: it should prefer the subject over the principal.")]
  public void Given_Subject_When_Apply_Then_SubjectRecorded()
  {
    ActorDtoBuilder principal = new ActorDtoBuilder().AsSystem();
    UserDtoBuilder subject = new UserDtoBuilder().WithRealmId(_faker.Random.Guid());
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal.Build()).WithSubject(subject.Build()).Build();
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(12));

    aggregate.Raise(new TestEvent(_faker.Lorem.Word()), party: party);

    Assert.Equal("SYSTEM", aggregate.Changes.Single().Principal);
    Assert.Equal(party.Subject!.GetActorId(), aggregate.CreatedBy);
    Assert.NotEqual(aggregate.Changes.Single().Principal, aggregate.CreatedBy);
  }

  [Fact(DisplayName = "ClearChanges: it should drop recorded changes without rewinding the version.")]
  public void Given_Changes_When_ClearChanges_Then_VersionKept()
  {
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(12));
    aggregate.Raise(new TestEvent(_faker.Lorem.Word()));
    aggregate.Raise(new TestEvent(_faker.Lorem.Word()));
    Assert.Equal(2, aggregate.Version);

    aggregate.ClearChanges();

    Assert.False(aggregate.HasChanges);
    Assert.Empty(aggregate.Changes);
    Assert.Equal(2, aggregate.Version);

    aggregate.Raise(new TestEvent(_faker.Lorem.Word()));
    Assert.Equal(3, aggregate.Version);
    Assert.Single(aggregate.Changes);
  }

  [Fact(DisplayName = "Apply: it should convert a local occurrence time to UTC.")]
  public void Given_LocalTime_When_Apply_Then_UniversalTime()
  {
    DateTime occurredOn = new(2026, 7, 8, 9, 10, 11, DateTimeKind.Local);
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(8));

    aggregate.Raise(new TestEvent(_faker.Lorem.Word()), occurredOn);

    Assert.Equal(occurredOn.AsUniversalTime(), aggregate.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, aggregate.CreatedOn.Kind);
    Assert.Equal(occurredOn, aggregate.Changes.Single().OccurredOn);
  }

  [Fact(DisplayName = "Apply: it should keep earlier event versions and clear the actor when a later change has no party.")]
  public void Given_LaterChangeWithoutParty_When_Apply_Then_ActorCleared()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(8));
    TestEvent created = new(_faker.Lorem.Word());
    aggregate.Raise(created, party: party);
    string createdBy = aggregate.CreatedBy!;

    TestEvent updated = new(_faker.Lorem.Word());
    aggregate.Raise(updated);

    Assert.Equal(1, created.Version);
    Assert.Equal(2, updated.Version);
    Assert.Equal(createdBy, aggregate.CreatedBy);
    Assert.Null(updated.Principal);
    Assert.Null(updated.Subject);
    Assert.Null(aggregate.UpdatedBy);
  }

  [Fact(DisplayName = "Apply: it should not initialize the creation audit when the version is already set.")]
  public void Given_ExistingVersion_When_Apply_Then_CreationSkipped()
  {
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(8));
    aggregate.SetVersion(4);
    ActingParty party = new ActingPartyBuilder().Build();

    aggregate.Raise(new TestEvent(_faker.Lorem.Word()), party: party);

    Assert.Null(aggregate.CreatedBy);
    Assert.Equal(default, aggregate.CreatedOn);
    Assert.Equal(5, aggregate.Version);
    Assert.Equal(party.Principal.GetActorId(), aggregate.UpdatedBy);
  }

  [Fact(DisplayName = "ClearChanges: it should keep the creation audit.")]
  public void Given_CreatedAggregate_When_ClearChanges_Then_AuditKept()
  {
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsApiKey().Build()).Build();
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(8));
    aggregate.Raise(new TestEvent(_faker.Lorem.Word()), party: party);
    string? createdBy = aggregate.CreatedBy;
    DateTime createdOn = aggregate.CreatedOn;

    aggregate.ClearChanges();

    Assert.Equal(createdBy, aggregate.CreatedBy);
    Assert.Equal(createdOn, aggregate.CreatedOn);
    Assert.Equal(1, aggregate.Version);
    Assert.Empty(aggregate.Changes);
  }

  [Fact(DisplayName = "Equals: it should compare the entity identifier.")]
  public void Given_Aggregates_When_Equals_Then_EntityIdCompared()
  {
    string entityId = _faker.Random.AlphaNumeric(12);
    TestAggregate left = new(entityId);
    TestAggregate right = new(entityId);
    TestAggregate other = new(_faker.Random.AlphaNumeric(12));

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, other);
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(entityId));
  }

  [Fact(DisplayName = "ToString: it should include the entity identifier.")]
  public void Given_Aggregate_When_ToString_Then_EntityId()
  {
    string entityId = _faker.Random.AlphaNumeric(12);
    TestAggregate aggregate = new(entityId);

    Assert.EndsWith($"(EntityId={entityId})", aggregate.ToString());
  }

  [Fact(DisplayName = "Changes: it should not allow callers to add changes directly.")]
  public void Given_Changes_When_Add_Then_NotSupportedException()
  {
    TestAggregate aggregate = new(_faker.Random.AlphaNumeric(8));
    ICollection<HistoryEvent> changes = Assert.IsAssignableFrom<ICollection<HistoryEvent>>(aggregate.Changes);

    Assert.Throws<NotSupportedException>(() => changes.Add(new TestEvent(_faker.Lorem.Word())));
  }

  private sealed class TestAggregate : AggregateRoot
  {
    public TestAggregate(string entityId)
    {
      EntityId = entityId;
    }

    public override string EntityId { get; protected set; }
    public override long Version { get; protected set; }
    public override string? CreatedBy { get; protected set; }
    public override DateTime CreatedOn { get; protected set; }
    public override string? UpdatedBy { get; protected set; }
    public override DateTime UpdatedOn { get; protected set; }

    public void Raise(HistoryEvent @event, DateTime? occurredOn = null, ActingParty? party = null)
    {
      Record(@event, occurredOn, party);
    }

    public void SetVersion(long version)
    {
      Version = version;
    }
  }

  private sealed class TestEvent : HistoryEvent
  {
    public TestEvent(string name)
    {
      Name = name;
    }

    public string Name { get; }
  }
}
