using Krakenar.Contracts.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

public sealed class ActorId
{
  public static ActorId System => new();

  public RealmId? RealmId { get; }
  public ActorType Type { get; }
  public Guid Id { get; }

  public ActorId(UserId userId)
  {
    RealmId = userId.RealmId;
    Type = ActorType.User;
    Id = userId.EntityId;
  }

  private ActorId()
  {
  }

  public override bool Equals(object? obj) => obj is ActorId actor && Equals(actor.RealmId, RealmId) && actor.Type == Type && actor.Id == Id;
  public override int GetHashCode() => HashCode.Combine(RealmId, Type, Id);
  public override string ToString() => new EntityKey(Type.ToString(), Id, RealmId).ToString();
}
