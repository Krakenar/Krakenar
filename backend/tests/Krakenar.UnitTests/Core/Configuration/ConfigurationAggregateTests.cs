using Krakenar.Core.Configuration.Events;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar.Core.Configuration;

[Trait(Traits.Category, Categories.Unit)]
public class ConfigurationAggregateTests
{
  [Fact(DisplayName = "Initialize: it should initialize the configuration and raise ConfigurationInitialized.")]
  public void Given_ValidArguments_When_Initialize_Then_Initialized()
  {
    SigningKey signingKey = new();
    UniqueNameSettings uniqueNameSettings = new("abcdefghijklmnopqrstuvwxyz");
    PasswordSettings passwordSettings = new(10, 4, true, true, true, true, "PBKDF2");
    DateTime initializedOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(
      signingKey,
      uniqueNameSettings,
      passwordSettings,
      initializedOn);

    Assert.Same(signingKey, configuration.SigningKey);
    Assert.Equal(uniqueNameSettings, configuration.UniqueNameSettings);
    Assert.Equal(passwordSettings, configuration.PasswordSettings);
    Assert.Equal(1, configuration.Version);
    Assert.Equal(initializedOn, configuration.CreatedOn);
    Assert.Equal(initializedOn, configuration.UpdatedOn);

    ConfigurationInitialized @event = Assert.IsType<ConfigurationInitialized>(Assert.Single(configuration.Changes));
    Assert.Same(signingKey, @event.SigningKey);
    Assert.Equal(uniqueNameSettings, @event.UniqueNameSettings);
    Assert.Equal(passwordSettings, @event.PasswordSettings);
  }

  [Fact(DisplayName = "Properties: it should throw InvalidOperationException when accessed before initialization.")]
  public void Given_Uninitialized_When_AccessingProperties_Then_InvalidOperationException()
  {
    ConfigurationAggregate configuration = new();

    Assert.Throws<InvalidOperationException>(() => configuration.SigningKey);
    Assert.Throws<InvalidOperationException>(() => configuration.UniqueNameSettings);
    Assert.Throws<InvalidOperationException>(() => configuration.PasswordSettings);
  }

  [Fact(DisplayName = "RotateSigningKey: it should update the signing key and raise ConfigurationSigningKeyRotated.")]
  public void Given_DifferentSigningKey_When_RotateSigningKey_Then_Rotated()
  {
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(), new UniqueNameSettings(), new PasswordSettings());
    configuration.ClearChanges();

    SigningKey nextKey = new();
    DateTime rotatedOn = new(2026, 12, 9, 13, 0, 0, DateTimeKind.Utc);

    configuration.RotateSigningKey(nextKey, rotatedOn);

    Assert.Same(nextKey, configuration.SigningKey);
    Assert.Equal(2, configuration.Version);
    Assert.Equal(rotatedOn, configuration.UpdatedOn);

    ConfigurationSigningKeyRotated @event = Assert.IsType<ConfigurationSigningKeyRotated>(Assert.Single(configuration.Changes));
    Assert.Same(nextKey, @event.SigningKey);
  }

  [Fact(DisplayName = "RotateSigningKey: it should not raise an event when the signing key is unchanged.")]
  public void Given_SameSigningKey_When_RotateSigningKey_Then_NoChanges()
  {
    SigningKey signingKey = new();
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(signingKey, new UniqueNameSettings(), new PasswordSettings());
    configuration.ClearChanges();

    configuration.RotateSigningKey(signingKey);

    Assert.Same(signingKey, configuration.SigningKey);
    Assert.Equal(1, configuration.Version);
    Assert.Empty(configuration.Changes);
  }

  [Fact(DisplayName = "Update: it should update changed settings and raise ConfigurationUpdated.")]
  public void Given_ChangedSettings_When_Update_Then_Updated()
  {
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(), new UniqueNameSettings(), new PasswordSettings());
    configuration.ClearChanges();

    UniqueNameSettings uniqueNameSettings = new("abc123");
    PasswordSettings passwordSettings = new(12, 6, false, true, true, true, "PBKDF2");
    DateTime updatedOn = new(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc);

    configuration.Update(uniqueNameSettings, passwordSettings, updatedOn);

    Assert.Equal(uniqueNameSettings, configuration.UniqueNameSettings);
    Assert.Equal(passwordSettings, configuration.PasswordSettings);
    Assert.Equal(2, configuration.Version);
    Assert.Equal(updatedOn, configuration.UpdatedOn);

    ConfigurationUpdated @event = Assert.IsType<ConfigurationUpdated>(Assert.Single(configuration.Changes));
    Assert.Equal(uniqueNameSettings, @event.UniqueNameSettings);
    Assert.Equal(passwordSettings, @event.PasswordSettings);
  }

  [Fact(DisplayName = "Update: it should not raise an event when settings are null or unchanged.")]
  public void Given_NoChanges_When_Update_Then_NoEventRaised()
  {
    UniqueNameSettings uniqueNameSettings = new("abc");
    PasswordSettings passwordSettings = new();
    ConfigurationAggregate configuration = ConfigurationAggregate.Initialize(new SigningKey(), uniqueNameSettings, passwordSettings);
    configuration.ClearChanges();

    configuration.Update(null, null);
    configuration.Update(new UniqueNameSettings("abc"), new PasswordSettings());

    Assert.Equal(1, configuration.Version);
    Assert.Empty(configuration.Changes);
  }
}
