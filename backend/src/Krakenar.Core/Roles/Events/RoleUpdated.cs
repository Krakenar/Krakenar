using Krakenar.Contracts;
using Krakenar.EventSourcing;

namespace Krakenar.Core.Roles.Events;

public sealed record RoleUpdated(
  Optional<DisplayName>? DisplayName,
  Optional<Description>? Description,
  IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null || CustomAttributes is not null;
}
