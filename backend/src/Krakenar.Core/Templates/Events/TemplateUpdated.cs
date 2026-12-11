using Krakenar.Contracts;

namespace Krakenar.Core.Templates.Events;

public sealed record TemplateUpdated(
  Optional<DisplayName>? DisplayName,
  Optional<Description>? Description,
  Optional<TemplateSubject>? TemplateSubject,
  TemplateContent? Content) : DomainEvent
{
  [JsonIgnore]
  public bool HasChanges => DisplayName is not null || Description is not null || TemplateSubject is not null || Content is not null;
}
