using Krakenar.Core.Realms;

namespace Krakenar.Core.Sessions;

[Trait(Traits.Category, Categories.Unit)]
public class SessionAggregateTests
{
  [Fact(DisplayName = "SessionId: it should round-trip through StreamId and EntityKey.")]
  public void Given_RealmAndGuid_When_Constructed_Then_RoundTrips()
  {
    RealmId realmId = RealmId.NewId();
    Guid entityId = Guid.NewGuid();

    SessionId sessionId = new(realmId, entityId);
    SessionId parsed = new(sessionId.StreamId);

    Assert.Equal(sessionId, parsed);
    Assert.Equal(realmId, parsed.RealmId);
    Assert.Equal(entityId, parsed.EntityId);
    Assert.Equal(Session.EntityType, parsed.GetEntityKey().Type);
  }
}
