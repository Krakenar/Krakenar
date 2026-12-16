using Krakenar.Contracts.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

public sealed class ActorId
{
  public const int MaximumLength = byte.MaxValue;
  public static ActorId System => new();

  public string Value { get; }

  public RealmId? RealmId { get; }
  public ActorType Type { get; }
  public Guid Id { get; }

  public ActorId(ActorType type, Guid id, RealmId? realmId = null)
  {
    if (!Enum.IsDefined(type))
    {
      throw new ArgumentOutOfRangeException(nameof(type));
    }

    EntityKey entity = new(type.ToString(), id, realmId);
    Value = entity.ToString();

    RealmId = realmId;
    Type = type;
    Id = id;
  }

  public ActorId(string value)
  {
    Value = value.Trim();

    EntityKey entity = EntityKey.Parse(Value);
    if (!Enum.TryParse(entity.Type, out ActorType type) || !Enum.IsDefined(type))
    {
      throw new ArgumentException($"The actor type '{entity.Type}' is not valid.", nameof(value));
    }

    RealmId = entity.RealmId;
    Type = type;
    Id = entity.Id;
  }

  public ActorId(UserId userId)
  {
    RealmId = userId.RealmId;
    Type = ActorType.User;
    Id = userId.EntityId;

    Value = new EntityKey(Type.ToString(), Id, RealmId).ToString();
  }

  private ActorId()
  {
    Value = new EntityKey(Type.ToString(), Id).ToString();
  }

  public override bool Equals(object? obj) => obj is ActorId id && id.Value == Value;
  public override int GetHashCode() => Value.GetHashCode();
  public override string ToString() => Value;
}
