using Krakenar.Core.Configuration.Events;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Configuration;

public sealed class ConfigurationAggregate : EventSourcing.AggregateRoot, IEntityProvider
{
  public const string EntityType = "Configuration";

  public new ConfigurationId Id { get; } = new();

  private SigningKey? _signingKey = null;
  public SigningKey SigningKey => _signingKey ?? throw new InvalidOperationException("The configuration has not been initialized.");

  private UniqueNameSettings? _uniqueNameSettings = null;
  public UniqueNameSettings UniqueNameSettings => _uniqueNameSettings ?? throw new InvalidOperationException("The configuration has not been initialized.");
  private PasswordSettings? _passwordSettings = null;
  public PasswordSettings PasswordSettings => _passwordSettings ?? throw new InvalidOperationException("The configuration has not been initialized.");

  private ConfigurationAggregate() : base(new ConfigurationId().StreamId)
  {
  }

  public static ConfigurationAggregate Initialize(
    SigningKey signingKey,
    UniqueNameSettings uniqueNameSettings,
    PasswordSettings passwordSettings,
    DateTime? initializedOn = null,
    ActingParty? party = null)
  {
    ConfigurationAggregate configuration = new();
    configuration.Raise(new ConfigurationInitialized(signingKey, uniqueNameSettings, passwordSettings), initializedOn, party);
    return configuration;
  }
  private void Handle(ConfigurationInitialized @event)
  {
    _signingKey = @event.SigningKey;

    _uniqueNameSettings = @event.UniqueNameSettings;
    _passwordSettings = @event.PasswordSettings;
  }

  public EntityKey GetEntityKey() => new(EntityType, Guid.Empty);

  public void RotateSigningKey(SigningKey signingKey, DateTime? rotatedOn = null, ActingParty? party = null)
  {
    if (!Equals(SigningKey, signingKey))
    {
      Raise(new ConfigurationSigningKeyRotated(signingKey), rotatedOn, party);
    }
  }
  private void Handle(ConfigurationSigningKeyRotated @event)
  {
    _signingKey = @event.SigningKey;
  }

  public void Update(UniqueNameSettings? uniqueNameSettings, PasswordSettings? passwordSettings, DateTime? updatedOn = null, ActingParty? party = null)
  {
    ConfigurationUpdated @event = new(
      Equals(UniqueNameSettings, uniqueNameSettings) ? null : uniqueNameSettings,
      Equals(PasswordSettings, passwordSettings) ? null : passwordSettings);

    if (@event.HasChanges)
    {
      Raise(@event, updatedOn, party);
    }
  }
  private void Handle(ConfigurationUpdated @event)
  {
    if (@event.UniqueNameSettings is not null)
    {
      _uniqueNameSettings = @event.UniqueNameSettings;
    }
    if (@event.PasswordSettings is not null)
    {
      _passwordSettings = @event.PasswordSettings;
    }
  }
}
