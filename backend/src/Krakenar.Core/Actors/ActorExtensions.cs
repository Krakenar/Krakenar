using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

public static class ActorExtensions
{
  public static string GetActorId(this ActorDto actor) => actor.Type == ActorType.System ? "SYSTEM" : actor.GetEntityId().ToString();
  public static string GetActorId(this UserDto user) => new EntityId(User.EntityType, user.Id, user.Realm?.Id).ToString();

  public static EntityId GetEntityId(this ActorDto actor)
  {
    if (actor.Type == ActorType.System)
    {
      throw new ArgumentException($"The type cannot be '{actor.Type}'.", nameof(actor));
    }
    return new EntityId(actor.Type.ToString(), actor.Id, actor.RealmId);
  }
}
