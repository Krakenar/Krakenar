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
    PasswordSettings settings = new(8, 8, true, true, true, true, "Argon2id");
    RealmUpdated updated = new(null, null, null, null, settings, null, null, null);

    string json = _serializer.Serialize(updated);
    RealmUpdated deserialized = Assert.IsType<RealmUpdated>(_serializer.Deserialize(typeof(RealmUpdated), json));

    Assert.NotNull(deserialized.PasswordSettings);
    Assert.Equal("Argon2id", deserialized.PasswordSettings.HashingStrategy);
    Assert.Equal(settings, deserialized.PasswordSettings);
  }

  [Fact(DisplayName = "Serialize: it should round-trip created realm password hashing strategy.")]
  public void Given_RealmCreatedPasswordSettings_When_RoundTrip_Then_HashingStrategyPreserved()
  {
    PasswordSettings settings = new(8, 8, true, true, true, true, "Argon2id");
    RealmCreated created = new(new("kraken"), new("0123456789abcdef0123456789abcdef"), new(), settings, true, true);

    string json = _serializer.Serialize(created);
    RealmCreated deserialized = Assert.IsType<RealmCreated>(_serializer.Deserialize(typeof(RealmCreated), json));

    Assert.Equal("Argon2id", deserialized.PasswordSettings.HashingStrategy);
    Assert.Equal(settings, deserialized.PasswordSettings);
  }
}
