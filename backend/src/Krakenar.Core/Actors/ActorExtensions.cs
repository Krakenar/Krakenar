using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Users;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

public static class ActorExtensions
{
  public static string GetActorId(this ActorDto actor) => actor.Type == ActorType.System ? "SYSTEM" : actor.GetEntity().ToString();
  public static string GetActorId(this UserDto user) => new Entity(User.EntityType, user.Id, user.Realm?.Id).ToString();

  public static Entity GetEntity(this ActorDto actor)
  {
    if (actor.Type == ActorType.System)
    {
      throw new ArgumentException($"The type cannot be '{actor.Type}'.", nameof(actor));
    }
    return new Entity(actor.Type.ToString(), actor.Id, actor.RealmId);
  }
}
