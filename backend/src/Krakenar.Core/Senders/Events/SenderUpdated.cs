using Krakenar.Contracts;

namespace Krakenar.Core.Senders.Events;

public sealed record SenderUpdated(Optional<DisplayName>? DisplayName, Optional<Description>? Description) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null;
}
