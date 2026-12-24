using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Krakenar.Infrastructure.Events;

namespace Krakenar.Infrastructure.Events;

[Trait(Traits.Category, Categories.Unit)]
public class EventSerializerPasswordSettingsTests
{
  private readonly EventSerializer _serializer = new();

  [Fact(DisplayName = "Serialize: it should round-trip realm password hashing strategy.")]
  public void Given_RealmUpdatedPasswordSettings_When_RoundTrip_Then_HashingStrategyPreserved()
  {
    PasswordSettings settings = new(10, 4, false, true, false, true, "Argon2id");
    RealmUpdated updated = new(null, null, null, null, settings, null, null, null);

    string json = _serializer.Serialize(updated);
    RealmUpdated deserialized = Assert.IsType<RealmUpdated>(_serializer.Deserialize(typeof(RealmUpdated), json));

    Assert.NotNull(deserialized.PasswordSettings);
    Assert.Equal(settings, deserialized.PasswordSettings);
    Assert.Equal("Argon2id", deserialized.PasswordSettings.HashingStrategy);
    Assert.Equal(10, deserialized.PasswordSettings.RequiredLength);
    Assert.Equal(4, deserialized.PasswordSettings.RequiredUniqueChars);
    Assert.False(deserialized.PasswordSettings.RequireNonAlphanumeric);
    Assert.True(deserialized.PasswordSettings.RequireLowercase);
    Assert.False(deserialized.PasswordSettings.RequireUppercase);
    Assert.True(deserialized.PasswordSettings.RequireDigit);
  }

  [Fact(DisplayName = "Serialize: it should round-trip created realm password hashing strategy.")]
  public void Given_RealmCreatedPasswordSettings_When_RoundTrip_Then_HashingStrategyPreserved()
  {
    PasswordSettings settings = new(12, 6, false, false, true, false, "Argon2id");
    UniqueNameSettings uniqueNameSettings = new("abcXYZ012-_");
    RealmCreated created = new(new("kraken"), new("0123456789abcdef0123456789abcdef"), uniqueNameSettings, settings, true, true);

    string json = _serializer.Serialize(created);
    RealmCreated deserialized = Assert.IsType<RealmCreated>(_serializer.Deserialize(typeof(RealmCreated), json));

    Assert.Equal(settings, deserialized.PasswordSettings);
    Assert.Equal("Argon2id", deserialized.PasswordSettings.HashingStrategy);
    Assert.Equal(uniqueNameSettings, deserialized.UniqueNameSetings);
  }

  [Fact(DisplayName = "Serialize: it should round-trip updated unique-name settings.")]
  public void Given_RealmUpdatedUniqueNameSettings_When_RoundTrip_Then_AllowedCharactersPreserved()
  {
    UniqueNameSettings uniqueNameSettings = new("abcXYZ");
    RealmUpdated updated = new(null, null, null, uniqueNameSettings, null, null, null, null);

    string json = _serializer.Serialize(updated);
    RealmUpdated deserialized = Assert.IsType<RealmUpdated>(_serializer.Deserialize(typeof(RealmUpdated), json));

    Assert.Equal(uniqueNameSettings, deserialized.UniqueNameSettings);
    Assert.Equal("abcXYZ", deserialized.UniqueNameSettings?.AllowedCharacters);
  }

  [Fact(DisplayName = "Serialize: it should round-trip a null unique-name allowed-character set.")]
  public void Given_NullAllowedCharacters_When_RoundTrip_Then_NullPreserved()
  {
    UniqueNameSettings uniqueNameSettings = new(allowedCharacters: null);
    RealmUpdated updated = new(null, null, null, uniqueNameSettings, null, null, null, null);

    string json = _serializer.Serialize(updated);
    RealmUpdated deserialized = Assert.IsType<RealmUpdated>(_serializer.Deserialize(typeof(RealmUpdated), json));

    Assert.NotNull(deserialized.UniqueNameSettings);
    Assert.Null(deserialized.UniqueNameSettings.AllowedCharacters);
  }

  [Fact(DisplayName = "Serialize: it should reject an empty hashing strategy during deserialization.")]
  public void Given_EmptyHashingStrategyJson_When_Deserialize_Then_ValidationException()
  {
    PasswordSettings settings = new(8, 8, true, true, true, true, "PBKDF2");
    RealmUpdated updated = new(null, null, null, null, settings, null, null, null);
    string json = _serializer.Serialize(updated).Replace("PBKDF2", string.Empty, StringComparison.Ordinal);

    Assert.ThrowsAny<Exception>(() => _serializer.Deserialize(typeof(RealmUpdated), json));
  }
}
