using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Configuration;

public class ConfigurationDto : IAggregateDto
{
  public Guid Id { get; set; }
  public long Version { get; set; }

  public ActorDto SecretChangedBy { get; set; } = new();
  public DateTime SecretChangedOn { get; set; }

  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }

  public override bool Equals(object? obj) => obj is ConfigurationDto configuration && configuration.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
