using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Users;
using Krakenar.Core.Users;

namespace Krakenar.Core.Actors;

[Trait(Traits.Category, Categories.Unit)]
public class ActorExtensionsTests
{
  private readonly Faker _faker = new();

  [Theory(DisplayName = "GetActorId: it should return the API key actor identifier.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_ApiKey_When_GetActorId_Then_ActorId(bool hasRealm)
  {
    ActorDtoBuilder builder = new ActorDtoBuilder()
      .AsApiKey()
      .WithId(_faker.Random.Guid())
      .WithDisplayName(_faker.Person.FullName)
      .WithEmailAddress(_faker.Person.Email)
      .WithPictureUrl(_faker.Person.Avatar);
    if (hasRealm)
    {
      builder.WithRealmId(_faker.Random.Guid());
    }
    ActorDto actor = builder.Build();

    Assert.Equal(new EntityId(actor.Type.ToString(), actor.Id, actor.RealmId).ToString(), actor.GetActorId());
    Assert.Equal(actor.GetActorId(), actor.GetEntityId().ToString());
  }

  [Theory(DisplayName = "GetActorId: it should return the user actor identifier.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_UserActor_When_GetActorId_Then_ActorId(bool hasRealm)
  {
    Guid id = _faker.Random.Guid();
    Guid? realmId = hasRealm ? _faker.Random.Guid() : null;
    ActorDto actor = new ActorDtoBuilder().AsUser().WithId(id).WithRealmId(realmId).Build();
    UserDto user = new UserDtoBuilder().WithId(id).WithRealmId(realmId).WithUniqueName(_faker.Internet.UserName()).Build();

    Assert.Equal(new EntityId(User.EntityType, user.Id, user.Realm?.Id).ToString(), user.GetActorId());
    Assert.Equal(user.GetActorId(), actor.GetActorId());
  }

  [Fact(DisplayName = "GetActorId: it should return SYSTEM when the actor type is System.")]
  public void Given_System_When_GetActorId_Then_System()
  {
    ActorDto actor = new ActorDtoBuilder().AsSystem().WithId(_faker.Random.Guid()).WithRealmId(_faker.Random.Guid()).Build();

    Assert.Equal("SYSTEM", actor.GetActorId());
  }

  [Fact(DisplayName = "GetEntityId: it should throw ArgumentException when the actor type is System.")]
  public void Given_System_When_GetEntityId_Then_ArgumentException()
  {
    ActorDto actor = new ActorDtoBuilder().AsSystem().Build();

    var exception = Assert.Throws<ArgumentException>(() => actor.GetEntityId());
    Assert.StartsWith("The type cannot be 'System'.", exception.Message);
    Assert.Equal("actor", exception.ParamName);
  }

  [Fact(DisplayName = "GetEntityId: it should accept an actor type that is not a defined enumeration value.")]
  public void Given_UndefinedType_When_GetEntityId_Then_EntityId()
  {
    ActorDto actor = new ActorDtoBuilder().WithId(_faker.Random.Guid()).Build();
    actor.Type = (ActorType)(-1);

    EntityId entity = actor.GetEntityId();

    Assert.Equal(actor.Type.ToString(), entity.Type);
    Assert.Equal(actor.Id, entity.Id);
    Assert.Equal(actor.GetActorId(), entity.ToString());
  }

  [Fact(DisplayName = "GetActorId: it should include a realm whose identifier is empty.")]
  public void Given_EmptyRealmId_When_GetActorId_Then_RealmIncluded()
  {
    Guid id = _faker.Random.Guid();
    UserDto user = new UserDtoBuilder().WithId(id).WithRealm(new RealmDto { Id = Guid.Empty, UniqueSlug = "realm" }).Build();
    ActorDto actor = new ActorDtoBuilder().AsUser().WithId(id).WithRealmId(Guid.Empty).Build();

    Assert.Equal(new EntityId(User.EntityType, id, Guid.Empty).ToString(), user.GetActorId());
    Assert.Equal(user.GetActorId(), actor.GetActorId());
    Assert.Contains(EntityId.ScopeSeparator, user.GetActorId());
  }

  [Fact(DisplayName = "GetActorId: it should ignore deletion and contact details.")]
  public void Given_DeletedActor_When_GetActorId_Then_IdentityOnly()
  {
    Guid id = _faker.Random.Guid();
    ActorDto actor = new ActorDtoBuilder().AsApiKey().WithId(id).WithEmailAddress(null).WithPictureUrl(null).Build();
    actor.IsDeleted = true;
    ActorDto other = new ActorDtoBuilder().AsApiKey().WithId(id).WithDisplayName(_faker.Person.FullName).Build();

    Assert.Equal(other.GetActorId(), actor.GetActorId());
  }
}
