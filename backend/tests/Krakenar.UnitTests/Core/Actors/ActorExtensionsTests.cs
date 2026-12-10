using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

[Trait(Traits.Category, Categories.Unit)]
public class ActorExtensionsTests
{
  [Fact(DisplayName = "ActorId: it should construct from a UserId.")]
  public void Given_UserId_When_ActorId_Then_Constructed()
  {
    UserId userId = UserId.NewId(RealmId.NewId());
    ActorId actorId = new(userId);

    Assert.NotNull(actorId);
  }
}
