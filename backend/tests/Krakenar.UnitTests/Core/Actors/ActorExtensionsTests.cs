using Krakenar.Contracts.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

[Trait(Traits.Category, Categories.Unit)]
public class ActorExtensionsTests
{
  [Fact(DisplayName = "ActorId.System: it should represent the system actor.")]
  public void Given_System_When_ActorId_Then_SystemProperties()
  {
    ActorId system = ActorId.System;

    Assert.Null(system.RealmId);
    Assert.Equal(ActorType.System, system.Type);
    Assert.Equal(Guid.Empty, system.Id);
    Assert.Equal(ActorId.System, system);
    Assert.Equal(ActorId.System.GetHashCode(), system.GetHashCode());
    Assert.Equal(new EntityKey(ActorType.System.ToString(), Guid.Empty).ToString(), system.ToString());
  }

  [Fact(DisplayName = "ActorId: it should construct from a UserId with a realm.")]
  public void Given_RealmUserId_When_ActorId_Then_Constructed()
  {
    RealmId realmId = RealmId.NewId();
    UserId userId = UserId.NewId(realmId);
    ActorId actorId = new(userId);

    Assert.Equal(realmId, actorId.RealmId);
    Assert.Equal(ActorType.User, actorId.Type);
    Assert.Equal(userId.EntityId, actorId.Id);
    Assert.Equal(new EntityKey(ActorType.User.ToString(), userId.EntityId, realmId).ToString(), actorId.ToString());
  }

  [Fact(DisplayName = "ActorId: it should construct from a UserId without a realm.")]
  public void Given_GlobalUserId_When_ActorId_Then_Constructed()
  {
    UserId userId = UserId.NewId(realmId: null);
    ActorId actorId = new(userId);

    Assert.Null(actorId.RealmId);
    Assert.Equal(ActorType.User, actorId.Type);
    Assert.Equal(userId.EntityId, actorId.Id);
    Assert.Equal(new EntityKey(ActorType.User.ToString(), userId.EntityId).ToString(), actorId.ToString());
  }

  [Fact(DisplayName = "Equals/GetHashCode: it should compare RealmId, Type, and Id.")]
  public void Given_ActorIds_When_Equals_Then_Compared()
  {
    RealmId realmId = RealmId.NewId();
    Guid id = Guid.NewGuid();
    ActorId left = new(new UserId(realmId, id));
    ActorId right = new(new UserId(realmId, id));
    ActorId differentId = new(new UserId(realmId, Guid.NewGuid()));
    ActorId differentRealm = new(new UserId(RealmId.NewId(), id));
    ActorId noRealm = new(new UserId(realmId: null, id));

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.NotEqual(left, differentId);
    Assert.NotEqual(left, differentRealm);
    Assert.NotEqual(left, noRealm);
    Assert.NotEqual(left, ActorId.System);
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(left.ToString()));
  }
}
