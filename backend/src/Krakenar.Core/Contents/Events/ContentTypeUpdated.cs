using Krakenar.Contracts;

namespace Krakenar.Core.Contents.Events;

public sealed record ContentTypeUpdated(
  bool? IsInvariant,
  Optional<DisplayName>? DisplayName,
  Optional<Description>? Description) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => IsInvariant.HasValue || DisplayName is not null || Description is not null;
}
