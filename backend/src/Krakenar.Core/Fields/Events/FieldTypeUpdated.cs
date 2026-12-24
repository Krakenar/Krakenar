using Krakenar.Contracts;

namespace Krakenar.Core.Fields.Events;

public sealed record FieldTypeUpdated(Optional<DisplayName>? DisplayName, Optional<Description>? Description) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null;
}
