using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Configuration;

public record ConfigurationDto
{
  public long Version { get; set; }

  public ActorDto SecretChangedBy { get; set; } = new();
  public DateTime SecretChangedOn { get; set; }

  public UniqueNameSettingsDto UniqueNameSettings { get; set; } = new();
  public PasswordSettingsDto PasswordSettings { get; set; } = new();

  public ActorDto CreatedBy { get; set; } = new();
  public DateTime CreatedOn { get; set; }

  public ActorDto UpdatedBy { get; set; } = new();
  public DateTime UpdatedOn { get; set; }
}
