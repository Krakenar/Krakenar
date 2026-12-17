using Krakenar.Core.Actors;
using Krakenar.Core.ApiKeys;
using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Localization;
using Krakenar.Core.Messages;
using Krakenar.Core.Passwords;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Senders;
using Krakenar.Core.Sessions;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Infrastructure.Converters;

[Trait(Traits.Category, Categories.Unit)]
public class EntityIdConvertersTests
{
  [Fact(DisplayName = "Entity id converters: they should round-trip stream identifiers.")]
  public void Given_EntityIds_When_SerializeThenDeserialize_Then_Equal()
  {
    AssertRoundTrip(new RealmIdConverter(), RealmId.NewId());
    AssertRoundTrip(new UserIdConverter(), UserId.NewId(realmId: null));
    AssertRoundTrip(new RoleIdConverter(), RoleId.NewId(realmId: null));
    AssertRoundTrip(new SessionIdConverter(), SessionId.NewId(realmId: null));
    AssertRoundTrip(new ApiKeyIdConverter(), ApiKeyId.NewId(realmId: null));
    AssertRoundTrip(new LanguageIdConverter(), LanguageId.NewId(realmId: null));
    AssertRoundTrip(new TemplateIdConverter(), TemplateId.NewId(realmId: null));
    AssertRoundTrip(new SenderIdConverter(), SenderId.NewId(realmId: null));
    AssertRoundTrip(new FieldTypeIdConverter(), FieldTypeId.NewId(realmId: null));
    AssertRoundTrip(new ContentTypeIdConverter(), ContentTypeId.NewId(realmId: null));
    AssertRoundTrip(new MessageIdConverter(), MessageId.NewId(realmId: null));
    AssertRoundTrip(new OneTimePasswordIdConverter(), OneTimePasswordId.NewId(realmId: null));
  }

  [Theory(DisplayName = "Entity id converters: they should return null for null, empty, and whitespace values.")]
  [InlineData("null")]
  [InlineData("\"\"")]
  [InlineData("\"   \"")]
  public void Given_NullOrWhitespace_When_DeserializeUserId_Then_Null(string json)
  {
    JsonSerializerOptions options = Options(new UserIdConverter());

    Assert.Null(JsonSerializer.Deserialize<UserId>(json, options));
  }

  [Fact(DisplayName = "Entity id converters: they should throw ArgumentException for an unexpected entity type.")]
  public void Given_WrongEntityType_When_DeserializeUserId_Then_ArgumentException()
  {
    JsonSerializerOptions options = Options(new UserIdConverter());
    string roleStreamId = RoleId.NewId(realmId: null).Value;

    ArgumentException exception = Assert.Throws<ArgumentException>(
      () => JsonSerializer.Deserialize<UserId>(JsonSerializer.Serialize(roleStreamId), options));

    Assert.Contains("User", exception.Message);
  }

  [Fact(DisplayName = "ActorIdConverter: it should round-trip and return null for blank values.")]
  public void Given_ActorId_When_Convert_Then_RoundTripAndNullForBlank()
  {
    JsonSerializerOptions options = Options(new ActorIdConverter());
    ActorId source = new(UserId.NewId(realmId: null));

    ActorId? destination = JsonSerializer.Deserialize<ActorId>(JsonSerializer.Serialize(source, options), options);

    Assert.Equal(source, destination);
    Assert.Null(JsonSerializer.Deserialize<ActorId>("\"\"", options));
  }

  [Fact(DisplayName = "ActorIdConverter: it should throw ArgumentException for an invalid actor type.")]
  public void Given_InvalidActorType_When_Deserialize_Then_ArgumentException()
  {
    JsonSerializerOptions options = Options(new ActorIdConverter());
    string invalid = RealmId.NewId().Value;

    ArgumentException exception = Assert.Throws<ArgumentException>(
      () => JsonSerializer.Deserialize<ActorId>(JsonSerializer.Serialize(invalid), options));

    Assert.Contains("actor type", exception.Message, StringComparison.OrdinalIgnoreCase);
  }

  private static void AssertRoundTrip<T>(JsonConverter<T> converter, T source)
  {
    JsonSerializerOptions options = Options(converter);
    string json = JsonSerializer.Serialize(source, options);
    T? destination = JsonSerializer.Deserialize<T>(json, options);

    Assert.Equal(source, destination);
  }

  private static JsonSerializerOptions Options(JsonConverter converter) => new()
  {
    Converters = { converter }
  };
}
