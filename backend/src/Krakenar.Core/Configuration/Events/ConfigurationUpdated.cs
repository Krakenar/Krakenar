using Krakenar.Core.Settings;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Configuration.Events;

public sealed record ConfigurationUpdated(UniqueNameSettings? UniqueNameSettings, PasswordSettings? PasswordSettings) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => UniqueNameSettings is not null || PasswordSettings is not null;
}
