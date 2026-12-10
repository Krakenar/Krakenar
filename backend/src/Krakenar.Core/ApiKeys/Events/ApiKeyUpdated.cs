using Krakenar.Contracts;

namespace Krakenar.Core.ApiKeys.Events;

public sealed record ApiKeyUpdated(
  DisplayName? DisplayName,
  Optional<Description>? Description,
  Optional<DateTime?>? ExpiresOn,
  IReadOnlyDictionary<Identifier, CustomAttributeValue>? CustomAttributes) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null || ExpiresOn is not null || CustomAttributes is not null;
}
